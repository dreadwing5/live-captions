# Live Captions

A Windows caption window in C# (.NET 10, Avalonia) with Whisper running on the same PC, or on another one running the same app. `README.md` explains the parts.

## Design

Space is the default theme, with Space Kickers as its reference. Reuse it, don't invent. Dark and Light are plain: same font and layout, rounded corners, one accent colour. Material uses the Material.Avalonia library for its controls, with Roboto. Check a visible change in all four.
- Colours are in `src/LiveCaptions/UI/Look.cs`, copied from the game's `Theme.uss`. The font is Rajdhani.
- In Space, amber marks the active control and anything that needs attention. Blue is for text still being worked out.
- Space panels have two cut corners and amber brackets. Shading is flat, two tones, with a near-black outline.
- Less text: no words where an icon or colour says it. No flashes or pops.
- The window stays fully see-through until the mouse is over it.

## Working agreements

- The app must run on any Windows PC by itself. Nothing in it may depend on SSH or on one particular computer.
- Save audio or captions only while Record is on, and show that it is on. Never upload them without the owner asking.
- Keep the window hidden from recordings by default.
- Commit atomically and only when asked. Never print the owner's personal details.
- Never merge into `main` or push to it without the owner's approval of that change.
- Record trade-offs in `docs/decisions.md`, newest first.
- Name branches `<type>/<short-description>`: `feature/`, `fix/`, `refactor/`, `chore/` or `release/`.
- Show every visible change with a screenshot in the pull request.

## Code guidelines

- Inline comments are `// TODO:`, `// NOTE:` or `// HACK:` and nothing else, and say why, not what. `///` summaries are fine.
- Delete what is unused in the same change. No stubs and no settings nothing reads.
- Tunable numbers are named constants with the unit in the name.

## Check a change

1. Run `dotnet test`.
2. Run `dotnet run --project src/LiveCaptions -- --test-file <wav>` and watch the captions through to the end.
3. After changing `Remote/`, also try it against a second computer.
