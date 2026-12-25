# Live Captions

<img src="src/LiveCaptions/Assets/icon.png" width="96" alt="Live Captions icon">

See-through captions for your mic, and for anything the computer plays, on top of whatever you are doing. Runs on one Windows PC, with nothing sent to a cloud service. A second PC with a faster graphics card can do the work instead.

![Live Captions, transparent and with the controls showing](docs/screenshot.png)

How it compares with the captions built into Windows: [docs/windows-live-captions.md](docs/windows-live-captions.md).

## Use it

Run `LiveCaptions.exe` and wait for "Listening". The frame stays visible until the first caption, so you can find it and move it. Nothing needs installing. The first start downloads a speech model (190 MB).

- **Move or resize:** drag anywhere, or drag an edge.
- **Controls:** hover to show text size, background, visibility in recordings, settings and close.
- **Recordings:** the window is hidden from OBS and other screen capture until you click the eye.
- **Record:** the round button saves the audio and a transcript with times. Press it again to stop, then click the path it shows to open the folder. The time stays on screen while it records.
- **Show or hide:** Ctrl+Alt+F10, or "Show captions" in the tray menu. It keeps listening while hidden.
- **Clicks:** "Let clicks pass through" in the tray menu makes the window ignore the mouse. Turn it off from the same menu.

Blue text is still being worked out. White text is final.

## Settings

<img src="docs/settings.png" width="345" alt="Settings window">

| Quality | Download | Good for |
|---|---|---|
| Fast | 60 MB | A PC without a usable graphics card |
| Balanced | 190 MB | Most PCs |
| Best | 574 MB | A dedicated graphics card |

**Listen to** chooses the microphone, the computer's own sound (videos and calls), or both. Two voices at the same moment do not transcribe well.

**Position** keeps the captions floating, or fixes them to the top or bottom of the screen, where other windows make room for them.

**Caption font** and **Caption colour** change only the captions.

![Captions fixed to the top, with two caption styles](docs/docked.png)

**Background transparency** goes from 0% (solid) to 100% (only the words). The captions change as you drag. The button on the caption window steps through 100%, 50% and 10%. The background stays at least half solid while the mouse is over it, so the buttons can be read.

**Theme** is Space, Dark, Light or Material (Google's Material Design). It also changes the caption colours: Light uses dark text with a white edge.

![The Space, Dark, Light and Material themes](docs/themes.png)

**Names to get right** is a list of words it would otherwise mishear.

## Recordings

Each recording gets its own folder in `Documents\Live Captions`, or in the folder set under "Save recordings in" in Settings. "Open recordings" in the tray menu goes there.

| File | What is in it |
|---|---|
| `audio.wav` | What the app heard: the mic, computer sound or both. About 115 MB an hour |
| `transcript.txt` | Every caption with its time, such as `[00:01:24] So I dash through the gap` |
| `subtitles.srt` | The same with start and end times, for video editors and players |

The sound is speech quality (16 kHz mono), so use OBS for the sound of a video. If the app closes in the middle of a phrase, that phrase is in the audio but not the transcript.

## Use another computer

1. On the faster PC, open Live Captions, turn on **Let another computer use this one**, and save. Settings then shows its address and pairing code. Allow it through the Windows firewall if asked.
2. On this PC, choose **Another computer** in Settings and enter both.

The connection is encrypted, and only a computer with the code can use it.

### Through an SSH tunnel

Live Captions knows nothing about SSH, but a tunnel works when the other PC is only reachable that way. Copy `LiveCaptions.exe` there, then keep this running:

```
ssh -L 48765:127.0.0.1:48765 my-pc "LiveCaptions.exe --server --quality best --stop-with-input"
```

It prints the pairing code, which stays the same each time. The address to enter is `127.0.0.1`.

## Options

| Option | What it does |
|---|---|
| `--server` | Transcribe for another computer, with no window. Only reachable from the same PC, as with a tunnel |
| `--lan` | With `--server`: accept other computers on the network |
| `--quality fast\|balanced\|best` | With `--server`: choose the speech model |
| `--stop-with-input` | With `--server`: stop when the input closes, such as when SSH disconnects |
| `--test-file speech.wav` | Use a recording instead of the mic (16 kHz, mono, 16-bit) |
| `--data folder` | Keep settings and models somewhere other than `%LOCALAPPDATA%\LiveCaptions` |

## How it works

```
mic -> SpeechSession (cuts phrases) -> WhisperEngine (graphics card, or processor) -> CaptionWindow
mic -> CaptionClient -> encrypted connection -> CaptionServer -> the same two steps -> CaptionWindow
```

Audio and captions are saved only while Record is on, and only on this PC.

| Path in `src/LiveCaptions` | What is there |
|---|---|
| `CaptionService.cs` | Runs captions here or remotely, and retries after a problem |
| `Audio/` | Microphone, computer sound, test recordings, and saving a recording |
| `Speech/` | Speech detection, phrase cutting, Whisper and model downloads |
| `Remote/` | Pairing, encryption, client and server |
| `UI/` | Windows, controls, colours and font |

## Build it

Needs the .NET 10 SDK.

- `dotnet run --project src/LiveCaptions` starts it.
- `dotnet test` runs the tests.
- `powershell -File tools/publish.ps1` makes `publish\LiveCaptions.exe`, one file that runs on any 64-bit Windows PC.
