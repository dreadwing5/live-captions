# Pixel Caption

A caption window for Linux in C# (.NET 10, Avalonia) with Whisper running on the same PC, or on another one running the same app. `docs/development.md` explains the parts.

## Design

It belongs with Pixel PDF and looks like it. Reuse that look, don't invent.
- Two themes and no more: Dusk (light, the default) and Lo-fi (dark). Check a visible change in both.
- Colours are in `src/PixelCaption/UI/Look.cs`, the same as Pixel PDF's. Titles are in Gelasio, the rest in the desktop's font.
- Panels have a thin line and a hard shadow to the lower right. Icons are pixelarticons, or drawn on their grid of 24.
- The accent marks the active control, words still being worked out, and anything that needs attention.
- Less text: no words where an icon or colour says it. No flashes or pops.
- The window stays fully see-through until the mouse is over it, apart from before the first caption. The cat is only there then.

## Working agreements

- Linux only, with GNOME on Ubuntu first. The app must run on any PC by itself. Nothing in it may depend on SSH or on one particular computer.
- Save audio or captions only while Record is on, and show that it is on. Never upload them without the owner asking.
- Captions never take the focus from the window the user types in.
- The repository is public: nothing personal in code, pictures or commits, and commits use the noreply address.
- Commit atomically and only when asked. Never print the owner's personal details.
- Never merge into `main` or push to it without the owner's approval of that change.
- Record trade-offs in `docs/decisions.md`, newest first.
- Keep the README short: what it is, setting it up, pictures. Details go in `docs/`.
- Name branches `<type>/<short-description>`: `feature/`, `fix/`, `refactor/`, `chore/` or `release/`.
- Show every visible change with a screenshot in the pull request.

## Code guidelines

- Inline comments are `// TODO:`, `// NOTE:` or `// HACK:` and nothing else, and say why, not what. `///` summaries are fine.
- Delete what is unused in the same change. No stubs and no settings nothing reads.
- Tunable numbers are named constants with the unit in the name.

## Check a change

1. Run `dotnet test`.
2. Run `dotnet run --project src/PixelCaption -- --test-file <wav>` and watch the captions through to the end.
3. After changing `Remote/`, also try it against a second computer.
