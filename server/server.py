import base64, glob, json, os, re, sys, threading, time
here = os.path.dirname(os.path.abspath(__file__))
for d in glob.glob(os.path.join(here, "venv", "Lib", "site-packages", "nvidia", "*", "bin")):
    os.add_dll_directory(d)
    os.environ["PATH"] = d + os.pathsep + os.environ["PATH"]
import numpy as np
from faster_whisper import WhisperModel
from faster_whisper.vad import VadOptions, get_speech_timestamps

SR = 16000
WORDS = "Claude, Claude Code, OBS, Unity, Space Kickers, GitHub, Spotify, dreadwing5"

# NOTE: Lines Whisper tends to invent when there is almost no speech
FAKE = re.compile(r"clos(ed|e) caption|subtitles? by|captions? by|amara\.org|www\.|thanks? (you )?for watching|see you (in the )?next (time|video)|^(thank you|you|bye)\W*$", re.I)

def say(**kw):
    sys.stdout.write(json.dumps(kw) + "\n")
    sys.stdout.flush()

model = WhisperModel(os.path.join(here, "model"), device="cuda", compute_type="int8_float16")

def text_of(audio, final):
    segs, _ = model.transcribe(audio, language="en", beam_size=5 if final else 1, hotwords=WORDS,
                               condition_on_previous_text=False, without_timestamps=True)
    segs = [s for s in segs if s.avg_logprob > -1.0 and not (s.no_speech_prob > 0.6 and s.avg_logprob < -0.6)]
    t = " ".join(s.text.strip() for s in segs).strip()
    sure = segs and min(s.avg_logprob for s in segs) > -0.35 and len(audio) > 0.8 * SR
    return "" if FAKE.search(t) and len(t) < 60 and not sure else t

# NOTE: The first run compiles GPU code, so do it before reporting ready.
text_of(np.zeros(SR, np.float32), False)
say(type="ready")

lock, chunks, closed = threading.Lock(), [], threading.Event()

def reader():
    for line in sys.stdin.buffer:
        try:
            a = np.frombuffer(base64.b64decode(line), np.int16).astype(np.float32) / 32768
        except ValueError:
            continue
        with lock:
            chunks.append(a)
    closed.set()

threading.Thread(target=reader, daemon=True).start()
# NOTE: start is the position of buf[0] in the whole session, in samples.
buf, start, last = np.zeros(0, np.float32), 0, ""
while True:
    done = closed.is_set()
    with lock:
        new, chunks[:] = list(chunks), []
    if new:
        buf = np.concatenate([buf, *new])
    elif not done:
        time.sleep(0.05)
        continue
    sp = get_speech_timestamps(buf, VadOptions(min_silence_duration_ms=500, speech_pad_ms=150)) if len(buf) else []
    if not sp:
        if done:
            break
        cut = max(0, len(buf) - SR // 2)
        buf, start = buf[cut:], start + cut
        if last:
            say(type="partial", text="")
            last = ""
        time.sleep(0.1)
        continue
    end = sp[-1]["end"]
    if done or len(buf) - end > 0.6 * SR or len(buf) > 14 * SR:
        t = text_of(buf[sp[0]["start"]:end], True)
        if t:
            say(type="final", text=t, t0=(start + sp[0]["start"]) / SR, t1=(start + end) / SR)
        buf, start, last = buf[end:], start + end, ""
        if done:
            break
    else:
        t = text_of(buf[sp[0]["start"]:], False)
        if t and t != last:
            say(type="partial", text=t, t1=(start + len(buf)) / SR)
            last = t
        time.sleep(0.25)
