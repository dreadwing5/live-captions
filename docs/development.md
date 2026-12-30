# How it is built

C# on .NET 10. The windows are made with Avalonia, sound comes from PipeWire, and Whisper recognises the speech. [decisions.md](decisions.md) says why, and what each choice costs.

```
mic or speakers -> SpeechSession (cuts phrases) -> WhisperEngine (graphics card, or processor) -> CaptionWindow
mic or speakers -> CaptionClient -- encrypted --> CaptionServer on another computer -> the same two steps
```

## Build it

You need the .NET 10 SDK (`dotnet-sdk-10.0` on Ubuntu) and PipeWire's programs (`pipewire-bin`).

```
dotnet run --project src/PixelCaption   # starts it
dotnet test                             # runs the tests
./install.sh                            # builds it and installs into your home folder; no password needed
./install.sh --remove                   # takes the program away, keeps settings, models and recordings
./package.sh                            # builds the .deb into dist/
```

Use the home folder or the package, not both: a version in the home folder is started before the package.

## The code

| Path in `src/PixelCaption` | What is there |
|---|---|
| `CaptionService.cs` | Runs captions here or on another computer, and tries again after a problem |
| `RunningApp.cs` | Lets a second start, such as `--toggle`, speak to the running app |
| `Audio/` | Microphone, computer sound, test recordings, and saving a recording |
| `Speech/` | Speech detection, phrase cutting, Whisper and model downloads |
| `Remote/` | Pairing, encryption, client and server |
| `UI/` | Windows, icons, colours and the cat. `X11.cs` has what Avalonia does not offer |

## Files on your PC

| Where | What |
|---|---|
| `~/.local/share/pixel-caption/settings.json` | Settings, with the pairing codes |
| `~/.local/share/pixel-caption/models` | Speech models |
| `~/Documents/Pixel Caption` | Recordings |
