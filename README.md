# Live Captions

<img src="app/assets/icon.png" width="96" alt="Live Captions icon">

See-through captions for your mic, on top of whatever you are doing. The laptop records the voice, the RTX computer turns it into text, and the words come back about half a second later.

![Live Captions, transparent and with the controls showing](docs/screenshot.png)

## Use it

Open **Live Captions** from the desktop and wait for it to say "Listening".

- **Move or resize:** drag anywhere, or drag an edge.
- **Controls:** hover to show text size, background, visibility in recordings, and close.
- **Recordings:** the window is hidden from OBS and other screen capture until you turn on "Show in recordings".
- **Clicks:** "Let clicks pass through" in the tray menu makes the window ignore the mouse. Turn it off from the same menu.

Blue text is still being worked out. White text is final.

## How it works

```
mic -> app/rtx_link.py -> SSH -> server/server.py (Whisper on the GPU) -> SSH -> app/window.py
```

Everything goes over one SSH connection, so no port is opened and nothing is sent to a cloud service. Audio and captions are not saved.

| Path | What is there |
|---|---|
| `app/main.py` | Start-up and options |
| `app/window.py` | The caption window, its controls and the tray menu |
| `app/rtx_link.py` | Microphone and the connection to the RTX computer |
| `app/theme.py`, `app/assets/` | Colours, font and icon, shared with Space Kickers |
| `server/server.py` | Speech detection and Whisper, runs on the RTX computer |
| `tools/` | Setup, server copy and the icon drawing |
| `docs/decisions.md` | Trade-offs and why they were made |

## Set it up

**On this PC** (needs [uv](https://docs.astral.sh/uv/)): run `powershell -File tools/setup.ps1`.

**On the RTX computer:** the app connects to the SSH host named `rtx` in `~/.ssh/config`, using a key. In that account's home folder:

1. Make a `live_captions` folder with a Python 3.13 virtual environment in `live_captions\venv`.
2. Install `server/requirements.txt` into it.
3. Download [faster-whisper-large-v3-turbo-ct2](https://huggingface.co/deepdml/faster-whisper-large-v3-turbo-ct2) into `live_captions\model`.
4. From this PC, run `powershell -File tools/deploy-server.ps1`.

## Change things

- **Names it mishears:** add them to `WORDS` in `server/server.py`, then run `tools/deploy-server.ps1`.
- **Another microphone:** start with `--mic "part of its name"`.
- **Test without a mic:** start with `--test-file speech.wav` (16 kHz, mono, 16-bit).
