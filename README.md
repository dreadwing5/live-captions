# Pixel Caption

<img src="install/dev.dreadwing5.PixelCaption.svg" width="96" alt="Pixel Caption icon">

Live captions for Linux, on top of whatever you are doing. For your mic, and for anything the computer plays: videos, calls, games.

![Captions appearing over a picture while someone speaks](docs/captions.gif)

The speech is recognised on your PC. Nothing goes to a cloud service.

## What it does

- **See-through:** only the words show, until your mouse is over them. You choose how solid the background is.
- **Stays out of the way:** let it float, or fix it to the top or bottom of the screen, where other windows make room.
- **Record:** saves the sound, a transcript with times, and subtitles for a video editor.
- **Borrow a faster PC:** a computer with a good graphics card can do the work for a slow laptop.
- **Two themes:** Dusk is light, Lo-fi is dark. They are the same as in [Pixel PDF](https://github.com/dreadwing5/pixel-pdf).

![Captions fixed to the top in Dusk and to the bottom in Lo-fi](docs/docked.png)

## Install

On Ubuntu 24.04 or later, download the `.deb` from the [releases](https://github.com/dreadwing5/pixel-caption/releases) and install it from its folder:

```
sudo apt install ./pixel-caption_1.0.0_amd64.deb
```

Or build it yourself with the .NET 10 SDK. This installs it into your home folder, without a password:

```
git clone https://github.com/dreadwing5/pixel-caption
cd pixel-caption
./install.sh
```

The first start downloads a speech model (190 MB).

## Set it up

1. Start Pixel Caption and wait for "Listening".
2. Move the mouse over the window and open the settings. Under **Listen to**, choose the microphone, computer sound or both.
3. For a shortcut to show and hide the captions, open GNOME's Settings, then Keyboard, View and Customise Shortcuts, Custom Shortcuts. Add one with the command `pixel-caption --toggle`.

<img src="docs/settings.png" width="380" alt="The settings">

Orange words are still being worked out. The icon in the top bar has the rest: record, hide, or let clicks pass through.

**[The guide](docs/guide.md)** explains every setting, recordings, and using another computer.

**Good to know**

- It understands English only.
- The captions are part of your screen, so they show in recordings and shared screens. Hide them first if you don't want that: GNOME has no way to leave a window out.
- The icon in the top bar needs the AppIndicator extension. Ubuntu has it already.

## Made with AI

This was my idea, and Claude Opus 5.6 wrote the code. I asked for C# because that's my main language. It is tested, and if anything is wrong with it, I take full responsibility: [open an issue](https://github.com/dreadwing5/pixel-caption/issues) and tell me.

## Contributing

Got a request, or something broke? [Open an issue](https://github.com/dreadwing5/pixel-caption/issues) or just send a pull request. You don't have to be good at C#. [CONTRIBUTING.md](CONTRIBUTING.md) has what helps the most and how to start.

## Licence

[MIT](LICENSE). It is built on [whisper.cpp](https://github.com/ggml-org/whisper.cpp) through [Whisper.net](https://github.com/sandrohanea/whisper.net), [Silero VAD](https://github.com/snakers4/silero-vad), [Avalonia](https://github.com/AvaloniaUI/Avalonia), [NAudio](https://github.com/naudio/NAudio), [pixelarticons](https://github.com/halfmage/pixelarticons) and the font [Gelasio](https://github.com/SorkinType/Gelasio). [install/copyright](install/copyright) lists them all with their licences.
