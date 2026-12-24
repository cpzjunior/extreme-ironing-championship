Contribute only changes that improve Extreme Ironing Championship's gameplay, correctness, clarity, accessibility or value as a didactic codebase. Preserve its purpose: a small, fully documented MonoGame sports game that people learn from by reading its code and docs.

When editing:

* Keep `Core/` free of MonoGame references; announce facts through `EventBus` events and never call scenes, audio or rendering from the rules.
* Express variants as data (`EventRules`, `RulesCatalog`, `GarmentTraits`, `RivalCatalog`); do not branch on `Discipline` inside the simulation.
* Keep hazards and moving platforms pure functions of time, and keep every course possible: `CourseTests` and `BalanceTests` check it.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly and keep the build free of warnings.
* Write code comments in English that explain why.
* Run `dotnet build` and `dotnet test`; add or update tests for changes in `Core/`. After changing physics, rules or the CPU, measure the averages again and update `RivalCatalog.ExpectedScore`.
* Add every new text key to the five files in `src/ExtremeIroningChampionship/Content/Lang/` (en, pt-BR, es, it, de) with Latin-1 characters and equal placeholders; add enum-derived keys to the key test.
* Keep `.md`, `.pt-BR.md` and `.ai.md` in sync; if a translation is not possible, update English and state it in the pull request.
* Add no images, sounds, music or fonts without redistribution rights; art stays primitive and audio stays synthesized.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal (`scripts/publish.ps1` checks this).

For new modes, disciplines or architecture changes, open an issue first and check consistency with `docs/`. Contributions are distributed under the MIT License.
