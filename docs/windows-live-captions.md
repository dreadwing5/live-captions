# Windows Live Captions and this app

What the captions built into Windows 11 offer, next to this app. The Windows column comes from [Microsoft's support page](https://support.microsoft.com/en-us/windows/use-live-captions-to-better-understand-audio-b52da59c-14b8-4031-aeeb-f6a47e6055df), read on 2026-12-25. "Not mentioned" means that page says nothing about it, not that Windows cannot do it.

**In short:** use Windows for other languages and translation. Use this app to caption your own voice, record with a transcript, or let a faster PC do the work.

## What gets captioned

| | Windows Live Captions | This app |
|---|---|---|
| Computer sound | Yes | Yes |
| Microphone | Yes, off at first | Yes, on at first |
| Both at once | The mic is captioned only when no other audio is | Mixed together. Overlapping voices come out badly |
| Choosing the microphone | Uses the Windows input setting | In the app's settings |
| Languages | 21, counting variants such as English (India) | English only |
| Translation | Copilot+ PCs: over 40 languages into English, 27 into Chinese (Simplified) | No |
| Hiding swear words | Optional | No |
| Names to get right | Not mentioned | Yes, but it can add names that were not said. See below |

## How it looks

| | Windows Live Captions | This app |
|---|---|---|
| Position | Top, bottom or floating | Top, bottom or floating |
| Makes room for itself at the top or bottom | Yes | Yes |
| Font and colour | Built-in and custom styles in Windows settings | Any installed font, six colours |
| Themes | Follows the light or dark mode of Windows | Space, Dark, Light, Material. Does not follow Windows |
| Background transparency | Part of a custom style [1] | Slider, 0% to 100% |
| Clicks pass through to what is behind | Not mentioned | Yes |
| Hidden from screen recordings | Not mentioned | Yes, unless turned off |
| Shows unfinished words in another colour | Not mentioned | Yes |
| Keyboard shortcut | Win+Ctrl+L | Ctrl+Alt+F10 |

[1] From the caption style editor in Windows settings, not from the support page.

## What it keeps, and where it runs

| | Windows Live Captions | This app |
|---|---|---|
| Works offline | Yes, after downloading a language | Yes, after downloading a speech model |
| Sends audio to a cloud service | No | No |
| Saves a transcript | No, captions are never stored | Only while Record is on: audio, transcript with times, and subtitles |
| Another PC can do the work | Not mentioned | Yes, encrypted, with a pairing code |
| Speech model | Microsoft's, built in | Whisper, in three sizes |
| Needs | Windows 11 22H2. Copilot+ PC and 24H2 for translation | 64-bit Windows, tested on Windows 11 only. A graphics card helps |
| Setting it up | Part of Windows | One file to run |

## Not compared

- **Accuracy and delay.** Nobody has run both on the same recording yet.
- **Names to get right.** On 36 phrases checked by ear, the list made no clear difference: 12% of words wrong with it, 11% without. Among 121 phrases it added names nobody said to 3 unclear ones.

## Could be added here

- Other languages and translation into English, with larger speech models
- Hiding swear words
- Following the light or dark mode of Windows
- Turning the mic down while the computer is speaking, as Windows does
