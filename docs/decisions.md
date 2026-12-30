# Decisions

What was chosen, why, what it costs, and when to look at it again. Newest first.

## 2026-12-30: The Pixel look and a new name

**Decision.** The app is called Pixel Caption and has Pixel PDF's two themes, Dusk and Lo-fi, instead of Space, Dark, Light and Material. Pixel PDF's cat waits in the window until the first caption.

**Why.** The owner: "use the pixel theme please, and just call it pixel caption."

**Trade-off.** Colours, icons, buttons, drop-downs and the cat are copies, so a change in Pixel PDF has to be made here too. Words without a panel behind them are light in both themes, because dark ones got lost on dark windows. The connection to another computer still greets with the old name, so that older versions can be reached.

**Revisit when** a third Pixel app needs the same parts.

## 2026-12-30: Linux instead of Windows

**Decision.** Windows support is gone. Sound comes from PipeWire's own programs, `pw-record` and `pw-cli`. Fixing the window to an edge and letting clicks through are X11 calls, which also work on Wayland through Xwayland.

**Why.** The owner moved to Linux and asked for GNOME only, still in C#. Running PipeWire's programs avoids native code of our own for sound.

**Trade-off.**
- Captions can no longer be hidden from screen recordings, as GNOME has nothing for it. On Windows that was the default.
- An app cannot claim a key by itself on GNOME 46. The user adds a shortcut for `pixel-caption --toggle` instead of the old Ctrl+Alt+F10.
- Without the AppIndicator extension there is no icon in the top bar.

**Revisit when** Avalonia draws on Wayland directly, as the X11 calls stop working there.

## 2026-12-25: Material theme and a transparency slider

**Decision.** Added Material as a fourth theme, using the Material.Avalonia library. The three background steps became a slider from 0% to 100%.

**Why.** The owner asked for Material UI and for control over the background's transparency.

**Trade-off.** The library adds a font and a second set of control styles to check. Its slider ignores clicks beside the handle, so the settings window handles those. The old background choice is not carried over; everyone starts at 100%.

**Revisit when** Material.Avalonia fixes the slider, or a light Material theme is wanted.

## 2026-12-25: Recording with a timed transcript

**Decision.** A Record button saves the audio as WAV, with the captions as text and as SRT subtitles. Times come from the audio itself, not the clock, so they match the file even when transcription runs late.

**Why.** The owner asked to record audio and get a transcription with timestamps.

**Trade-off.** WAV is large, but survives a crash and is what voice training needs. Times are per phrase, not per word. With another computer, both need this version, or the transcript stays empty.

**Revisit when** recordings take too much space, or subtitles need shorter lines.

## 2026-12-25: Features from Windows Live Captions

**Decision.** Added computer sound, a fixed position at the top or bottom of the screen, caption fonts and colours, and a shortcut to show or hide.

**Why.** The owner asked for the features Windows Live Captions has. Other languages and translation were left for later, as they need different, larger models.

**Trade-off.** With "Both", the mic and the computer are mixed into one stream, so captions do not say who spoke. Without headphones the mic also hears the speakers. The shortcut is fixed, because Windows' own Win+Ctrl+L is taken.

**Revisit when** captions should be labelled by speaker, or another app needs Ctrl+Alt+F10.

## 2026-12-25: Three themes, with Space as the default

**Decision.** Settings offers Space, Dark and Light. Space keeps the Space Kickers look. Dark and Light share its font and layout but have rounded corners and no brackets.

**Why.** The owner asked for a light mode, a dark mode and the space one.

**Trade-off.** Every visible change now has to be checked three times. The theme does not follow the Windows setting.

**Revisit when** following Windows is wanted.

## 2026-12-25: C# instead of Python, and no dependence on SSH

**Decision.** The app was rewritten in C# with Avalonia and Whisper.net. It transcribes on the PC it runs on, and another PC is optional. This replaces "Audio travels over SSH" below.

**Why.** The owner wants it to run on any computer, with SSH only as one way to reach another one. C# gives one file with nothing to install, and Whisper.net uses AMD, Intel and NVIDIA graphics cards through Vulkan.

**Trade-off.** The file is about 97 MB. On a laptop, captions trail further behind than on the RTX computer.

**Revisit when** captions are wanted on macOS or Linux. The window hiding, click-through and microphone code are Windows only.

## 2026-12-25: Pairing code instead of certificates

**Decision.** The two computers prove they know the pairing code while agreeing on keys: ECDH P-256, then HKDF with the code mixed in, then AES-256-GCM. All three come from .NET.

**Why.** The first version used TLS with a certificate made at start. Windows refused to load it in an SSH session ("Access denied"), so the server could not start there.

**Trade-off.** The message format is our own and has had no outside review. Tests cover a wrong code, changed messages, replayed messages and unreadable traffic.

**Revisit when** the port should be reachable from the internet. It is meant for a home network or a tunnel.

## 2026-12-25: Whisper only looks at the length of the phrase

**Decision.** Whisper is given a window as long as the phrase, not its usual 30 seconds. Repeated phrases are cut to one, and a final caption that looped is transcribed again with the full window.

**Why.** It is two to four times faster on a laptop. Short windows make Whisper more likely to loop, such as "make our life, make our life".

**Trade-off.** A looped caption takes longer, up to 4.5 seconds in one test. Someone who really says a phrase four times in a row sees it once.

**Revisit when** a faster model makes the full window affordable.

## 2026-12-25: A desktop window instead of a browser page

**Decision.** The captions are drawn by a PySide6 window. The first version was a web page in an Edge app window.

**Why.** The owner asked "how do we make it transparent", and a browser window cannot be see-through. A desktop window can also hide itself from screen recordings.

**Trade-off.** It needs about 200 MB of libraries, and it only runs on Windows. The page's OBS overlay mode is gone; "Show in recordings" replaces it.

**Revisit when** captions are wanted on a phone or another computer.

## 2026-12-25: Audio travels over SSH

**Decision.** The app starts the server through SSH and uses that connection for audio and text.

**Why.** SSH to the RTX computer already worked. Nothing extra listens on the network and the audio is encrypted.

**Trade-off.** The model loads at each start, so "Listening" takes 10 to 40 seconds to appear.

**Revisit when** the wait becomes annoying. The alternative is a server that is always running and keeps about 1 GB of video memory in use.
