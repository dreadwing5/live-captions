# Guide

## The window

- **Move or resize:** drag anywhere, or drag an edge.
- **Buttons:** move the mouse over the window. They are record, smaller text, larger text, transparency, settings and close.
- **Show or hide:** "Show captions" in the top bar menu, or `pixel-caption --toggle`. It keeps listening while hidden.
- **Clicks:** "Let clicks pass through" in the top bar menu makes the window ignore the mouse. Turn it off from the same menu.

Starting Pixel Caption a second time shows the window of the one that is running.

## Settings

| Quality | Download | Good for |
|---|---|---|
| Fast | 60 MB | A PC without a usable graphics card |
| Balanced | 190 MB | Most PCs |
| Best | 574 MB | A dedicated graphics card |

- **Listen to:** the microphone, the computer's own sound, or both. With both, wear headphones, or the microphone hears the speakers too. Two voices at the same moment do not transcribe well.
- **Names to get right:** words it would otherwise mishear.
- **Position:** floating, or fixed to the top or bottom of the screen.
- **Caption font** and **caption colour:** these change only the captions.
- **Background transparency:** from 0% (solid) to 100% (only the words). The button on the window steps through 100%, 50% and 10%. The background turns solid while the mouse is over it, so the buttons can be read.

## Recordings

Each recording gets its own folder in `Documents/Pixel Caption`, or in the folder set under "Save recordings in". "Open recordings" in the top bar menu goes there.

| File | What is in it |
|---|---|
| `audio.wav` | What the app heard: the microphone, computer sound or both. About 115 MB an hour |
| `transcript.txt` | Every caption with its time, such as `[00:01:24] So I dash through the gap` |
| `subtitles.srt` | The same with start and end times, for video editors and players |

The sound is speech quality (16 kHz mono), so use OBS for the sound of a video. If the app closes in the middle of a phrase, that phrase is in the audio but not in the transcript.

Sound and captions are saved only while Record is on, and only on this PC.

## Use another computer

1. On the faster PC, open Pixel Caption, turn on **Let another computer use this one**, and save. The settings then show its address and pairing code. If it has a firewall, open TCP port 48765.
2. On this PC, choose **Another computer** and enter both.

The connection is encrypted, and only a computer with the code can use it.

### Through SSH

If you can only reach the other PC with SSH, install Pixel Caption there and keep this running:

```
ssh -L 48765:127.0.0.1:48765 my-pc "pixel-caption --server --quality best --stop-with-input"
```

It prints the pairing code, which stays the same each time. The address to enter is `127.0.0.1`.

## Options

| Option | What it does |
|---|---|
| `--toggle` | Show or hide the captions of the running app |
| `--server` | Transcribe for another computer, with no window. Only reachable from the same PC, as with SSH |
| `--lan` | With `--server`: accept other computers on the network |
| `--quality fast\|balanced\|best` | With `--server`: choose the speech model |
| `--stop-with-input` | With `--server`: stop when the input closes, such as when SSH disconnects |
| `--test-file speech.wav` | Use a recording instead of the microphone (16 kHz, mono, 16-bit) |
| `--data folder` | Keep settings and models somewhere other than `~/.local/share/pixel-caption` |
