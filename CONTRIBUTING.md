| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contributing

Contributions to Extreme Ironing Championship are welcome. The code is meant to be read as much
as played, so clearer code and better explanations count as much as new features.

## Issues

For a bug, tell the game version (shown on the main menu), the operating system, the control
scheme, the event, the steps to reproduce it, what happened and what you expected. For an idea,
explain the motivation and how it changes the way the game is played.

## Pull requests

Keep them focused and explain what changed and why. For new modes, disciplines or architecture
changes, open an issue first.

Before opening one:

- Run `dotnet build` and `dotnet test`. Warnings are errors.
- Play the change at least once: tests do not show whether something is fun.

## Code guidelines

- Keep `Core/` free of MonoGame.
- Announce what happened through the `EventBus`; do not call scenes or audio from the rules.
- A new variant is a new value in a catalog, not a new `if` on the discipline.
- Document every public member with `/// <summary>` and write every `using`.
- Write comments in English that explain why.
- Add or update tests for changes in `Core/`, and back balance changes with simulated events
  (see [how to](docs/03-how-to/README.md#simulate-the-balance)).

## Translations

- A new text needs its key in the five files of `src/ExtremeIroningChampionship/Content/Lang/`.
- Use only Latin-1 characters (the fonts have nothing else) and short texts.
- Documentation changes should reach English, Portuguese and the `ai` version. If you cannot
  translate, change English and say so in the pull request.

## Assets

Art is made of primitive shapes and audio is synthesized. Do not add files that you do not have
the right to share. New fonts need a license that allows redistribution.

## License

By contributing, you agree that your contributions are distributed under the [MIT License](LICENSE).
