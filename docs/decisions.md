# Decisions

What was chosen, why, what it costs, and when to look at it again. Newest first.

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
