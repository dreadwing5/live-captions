# Live Captions

A desktop caption window (PySide6) on the laptop, with Whisper running on the RTX computer over SSH. `README.md` explains the parts.

## Design

Space Kickers is the reference for the look. Reuse it, don't invent:
- Colours are in `app/theme.py`, copied from the game's `Theme.uss`. The font is Rajdhani.
- Amber marks the active control and anything that needs attention. Blue is for text still being worked out.
- Panels have two cut corners and amber brackets. Shading is flat, two tones, with a near-black outline.
- Less text: no words where an icon or colour says it. No flashes or pops.
- The window stays fully see-through until the mouse is over it.

## Working agreements

- Never save or upload audio or captions without the owner asking.
- Keep the window hidden from recordings by default.
- Commit atomically and only when asked. Never print the owner's personal details.
- Never merge into `main` or push to it without the owner's approval of that change.
- Record trade-offs in `docs/decisions.md`, newest first.
- Name branches `<type>/<short-description>`: `feature/`, `fix/`, `refactor/`, `chore/` or `release/`.
- Show every visible change with a screenshot in the pull request.

## Code guidelines

- Inline comments are `# TODO:`, `# NOTE:` or `# HACK:` and nothing else, and say why, not what.
- Delete what is unused in the same change. No stubs and no settings nothing reads.
- Tunable numbers are named constants with the unit in the name.

## Check a change

Run `.venv\Scripts\python.exe app\main.py --test-file <wav>` and watch the captions. After editing `server/server.py`, run `tools/deploy-server.ps1` first.
