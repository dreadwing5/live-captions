# Contributing

Bugs, ideas, small fixes, a feature you miss: all welcome. Just open a pull request. If you are not sure it fits, open an issue first and ask, so you don't work for nothing.

This is a personal project made for fun, so I may be slow to answer. The code was written by an AI, and a second pair of eyes is worth a lot.

## Good ways to help

- **Try it on another desktop or Linux.** It is only tested on Ubuntu 24.04 with GNOME.
- **Try it with two screens, or a scaled one.** Fixing the captions to an edge has only been tested on one screen.
- **Read the code** and say what is wrong or too complicated.
- **Build what is missing:** other languages, who is speaking, ARM.

## Report a bug

Please say:

1. What you did, what you expected, and what happened instead.
2. Your Linux, its version and its desktop, and the version of Pixel Caption.
3. What it prints when you start it in a terminal with `pixel-caption`.
4. For wrong or slow captions: the quality you chose and your graphics card.

Please do not attach recordings of other people.

## Set it up

You need the .NET 10 SDK. On Ubuntu 24.04 or later:

```
sudo apt install dotnet-sdk-10.0 pipewire-bin
git clone https://github.com/dreadwing5/pixel-caption
cd pixel-caption
dotnet test
dotnet run --project src/PixelCaption -- --data /tmp/pixel-caption
```

`--data` gives it settings and models of its own, so it does not touch the ones you use. [docs/development.md](docs/development.md) shows where to find things, and [docs/decisions.md](docs/decisions.md) says why they are as they are.

## Make a change

1. Make a branch: `fix/window-position` or `feature/spanish`.
2. Change one thing. Two things are two pull requests.
3. Add a test if it can be tested without a window.
4. Run `dotnet test`.
5. If you touched a window, look at it in both themes, floating and fixed to an edge.
6. If you chose between two ways, add a few lines to `docs/decisions.md`: what, why, and what it costs.

## Open the pull request

A good one has a title that says what changes, a line on why, a picture if it can be seen, and what you tested and did not. It does not have to be perfect.

**Using AI is fine**, all of this was made with it. Say so, and try the result yourself before you send it.

## Please keep out

Recordings of people, keys and passwords, and names or paths from your PC. That goes for code, tests, pictures and issues.

By sending a change you agree that it is published under the [MIT licence](LICENSE).
