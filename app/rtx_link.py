import base64
import json
import queue
import subprocess
import threading
import time
import wave

import sounddevice as sd
from PySide6.QtCore import QObject, Signal

SAMPLE_RATE = 16000
BLOCK_SAMPLES = 1600
QUEUE_BLOCKS = 50
RETRY_SECONDS = 3
SSH = ["ssh", "-o", "BatchMode=yes", "-o", "ConnectTimeout=8", "-o", "ServerAliveInterval=5",
       "-o", "ServerAliveCountMax=3", "rtx",
       r"live_captions\venv\Scripts\python.exe -u live_captions\server.py"]


class RtxLink(QObject):
    """Sends the mic to the RTX computer over SSH and emits the captions it returns."""

    status = Signal(str)
    partial = Signal(str)
    final = Signal(str)
    finished = Signal()

    def __init__(self, mic: str, test_file: str | None = None):
        super().__init__()
        self.mic, self.test_file = mic, test_file
        self.audio: queue.Queue[bytes] = queue.Queue(QUEUE_BLOCKS)
        self.stopping = threading.Event()
        self.process: subprocess.Popen | None = None
        self.thread = threading.Thread(target=self._run, daemon=True)

    def start(self):
        self.thread.start()

    def stop(self):
        self.stopping.set()
        self.thread.join(4)
        if self.process and self.process.poll() is None:
            self.process.kill()

    def _run(self):
        if self.test_file:
            self._session(self._file_blocks)
            self.finished.emit()
            return
        while not self.stopping.is_set():
            try:
                with self._open_mic():
                    while not self.stopping.is_set():
                        self._session(self._mic_blocks)
                        if not self.stopping.is_set():
                            self.status.emit("RTX offline, retrying")
                            self.stopping.wait(RETRY_SECONDS)
            except sd.PortAudioError:
                self.status.emit("Microphone not available, retrying")
                self.stopping.wait(RETRY_SECONDS)

    def _open_mic(self) -> sd.RawInputStream:
        apis = sd.query_hostapis()
        # NOTE: DirectSound converts to 16 kHz for us. WASAPI refuses any rate but the mic's own.
        found = [i for i, d in enumerate(sd.query_devices())
                 if self.mic.lower() in d["name"].lower() and d["max_input_channels"]
                 and "DirectSound" in apis[d["hostapi"]]["name"]]
        return sd.RawInputStream(samplerate=SAMPLE_RATE, blocksize=BLOCK_SAMPLES, channels=1, dtype="int16",
                                 device=found[0] if found else None,
                                 callback=lambda data, *_: self._push(bytes(data)))

    def _push(self, block: bytes):
        try:
            self.audio.put_nowait(block)
        except queue.Full:
            pass

    def _mic_blocks(self):
        while not self.audio.empty():
            self.audio.get_nowait()
        while not self.stopping.is_set():
            try:
                yield self.audio.get(timeout=0.5)
            except queue.Empty:
                yield b""

    def _file_blocks(self):
        with wave.open(self.test_file) as w:
            began, sent = time.monotonic(), 0
            while (block := w.readframes(BLOCK_SAMPLES)) and not self.stopping.is_set():
                sent += len(block) // 2
                time.sleep(max(0, began + sent / SAMPLE_RATE - time.monotonic()))
                yield block

    def _session(self, blocks):
        self.status.emit("Connecting to the RTX")
        p = self.process = subprocess.Popen(SSH, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                            stderr=subprocess.DEVNULL, creationflags=subprocess.CREATE_NO_WINDOW)
        ready = threading.Event()
        reader = threading.Thread(target=self._read, args=(p, ready), daemon=True)
        reader.start()
        while not ready.wait(0.2):
            if p.poll() is not None or self.stopping.is_set():
                p.kill()
                return
        try:
            for block in blocks():
                if p.poll() is not None:
                    break
                if block:
                    p.stdin.write(base64.b64encode(block) + b"\n")
                    p.stdin.flush()
            p.stdin.close()
            p.wait(3 if self.stopping.is_set() else 15)
        except (OSError, subprocess.TimeoutExpired):
            p.kill()
        reader.join(3)

    def _read(self, p: subprocess.Popen, ready: threading.Event):
        for line in p.stdout:
            try:
                message = json.loads(line)
            except ValueError:
                continue
            if message["type"] == "ready":
                ready.set()
                self.status.emit("Listening")
            elif message["type"] == "partial":
                self.partial.emit(message["text"])
            else:
                self.final.emit(message["text"])
