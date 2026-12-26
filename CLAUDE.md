# CLAUDE.md

Guidance for working in this repo. Keep it terse; move task-specific procedure into skills (see **Skills** below).

## Maintaining this file

- **Update in the same turn** you change anything documented here (architecture, layering, a convention, a build/run/test command) — unprompted. The doc edit is part of the change.
- When the user corrects a convention, record it here (or in the relevant skill) the same turn. Verify prose against code when they might disagree.

## Project overview

**Digimon World 1 (PS1)** companion desktop app — **.NET 10 / WPF, Windows-only**. Calculates evolution outcomes, reads live game state from the **DuckStation** emulator via process-memory (Win32 P/Invoke), bundles tools (Digi-Wiki, Tamer Vision overlay, cheat sheet, music player). Ships via **Velopack** auto-updater. A website variant, `Frontend.Web` (Blazor WebAssembly on Cloudflare Pages), has the parts that need no emulator: calculator, evolution tree and wiki. Version in [`Version.props`](DigimonWorldNet6/Version.props).

- **Solution:** `DigimonWorldNet6/DigimonWorld.sln` (nested one level under repo root)
- **SDK:** .NET 10 pinned in `DigimonWorldNet6/global.json` (git-ignored, so local only; `release.yml` sets its own `dotnet-version`); C# 14, nullable enabled everywhere
- No lint step — compiler/analyzer warnings are the linter.

## Build, run, test

Run from repo root (`C:\git\DigimonWorldNet6`).

```powershell
dotnet build DigimonWorldNet6/DigimonWorld.sln
dotnet run --project DigimonWorldNet6/Frontend.WPF/Frontend.WPF.csproj
dotnet run --project DigimonWorldNet6/Frontend.Web/Frontend.Web.csproj   # http://localhost:5110
dotnet test DigimonWorldNet6/DigimonWorld.sln
dotnet test DigimonWorldNet6/DigimonWorld.sln --filter "FullyQualifiedName~SomeTestNameOrClass"
```

## Architecture

Project layering (leaf → top):

```
Shared                enums, constants, extensions, Rx EventHubs, config DTOs
  ← MemoryAccess      DuckStation process-memory via P/Invoke
  ← Domain            UserDigimon (singleton UserDigimon.Instance), Session (static HistoricEvolutions)
  ← Evolution.Calculator.Core   evolution engine
  ← Frontend.Common            what every frontend shares: texts, tooltips, display lists, WPF-free view models, images, music
  ← Frontend.WPF (WinExe)       MVVM UI
  ← Frontend.Web                website, next to Frontend.WPF
```

- **Several frontends, one backend.** Everything below `Frontend.WPF` targets plain `net10.0` and must stay free of WPF and Windows-only calls at startup, because `Frontend.Web` runs it in a browser. Game rules and data go in `Shared` or `Evolution.Calculator.Core`; anything two frontends would both need goes in `Frontend.Common`; a frontend project holds only its own screens, view models tied to its UI framework, and platform services (sound, emulator picker). Never reference one frontend from another.
- **Shared assets** live in `Frontend.Common` (`Images`, `Fonts`, `Music`, `SFX`). `Frontend.WPF.csproj` embeds them under the same names, so XAML keeps using `/Images/...`. Wiki pictures: `Images/Wiki/<Topic>/`. `Images/Web` is only for the website, and the desktop app does not embed it: a smaller WebP copy of every Digimon picture, and the icons of the installed site. The build copies what the site uses into `Frontend.Web/wwwroot` (git-ignored, list in `Frontend.Web.csproj`). File names must match the code in exact case, because the web server is case-sensitive. New wiki topics also go in `WikiCatalog`, which the website uses.
- **Texts used by both frontends** are constants in `Frontend.Common/Constants`, never typed in a screen: titles in `UiText`, stat names in `StatLabel`, names of wiki topics and links in `WikiLabel`, tooltips and narrator texts in their own classes. A text only one frontend uses can stay in its screen.
- **Website:** it takes the style (colors, borders, font, images) and the content of the desktop app, but has its own website layout for phone to large monitor. No inline styles or scripts: a strict security policy blocks them. It can be installed on a phone and works offline; what the browser stores is in `service-worker.published.js`, and the worker does nothing with `dotnet run`. Rules, hosting and known traps are in `docs/web-variant-design.md`; read it before changing `Frontend.Web`.
- **Releases:** separate workflows. `release.yml` ("WPF CD") for the desktop app, `web-release.yml` ("Website CD") for the website (both by hand); `web-ci.yml` ("Website CI") tests and builds the website on every push or pull request that can affect it.
- Test projects mirror source folders. `Domain` exposes `InternalsVisibleTo` to `Evolution.Calculator.Tests`, `Frontend.WPF` and `Frontend.WPF.Tests`.
- `UserDigimon`/`Session` live in **`Domain`**. Tests build throwaway `UserDigimon`s with `DigimonBuilder`.
- **Cross-project comms = static EventHubs** in `Shared/Services/Events/` (`EmulatorLinkEventHub`, etc.): private `Subject`/`BehaviorSubject` → public `IObservable<T>` → static `Signal…()`. Consumers collect subs in a `CompositeDisposable`; **UI-bound subs must `.ObserveOn(SynchronizationContext.Current!)`** (signals + the 1s poll fire on background threads).
- **Evolution engine:** `EvolutionCalculator.CalculateEvolutionResult` dispatches by `EvolutionStage` (Strategy) to a stage calculator; pulls a priority-ordered `IEvolutionCriteria` list filtered by `GameVariant` (`[Flags]`); evolution "enabled" when **≥3 of 4 criteria categories** met; an Ultimate gives `NotApplicable`; all enabled candidates are scored in list order and the highest score wins (first one on a tie); a historic candidate is skipped while the current best is new. Original carries the score and stat count of a losing candidate over to the next one (a game bug), Vice does not. For Rookies the score is the number of categories met, and the stats category only needs the highest stat to be one the Rookie requires. These rules match the code of the original game and Vice; don't "fix" oddities without checking the game. Criteria-list order is load-bearing. Pinned in `EvolutionEngineBehaviorTests`.
- **Evolution data:** the stored criteria and mapper lists are the base (checked against the US game); while connected, the game's own tables lead. The mappers ask `LiveEvolutionCriteriaProvider` first, which returns null without a connection or when a Digimon's data is not usable. Raw tables: `EvolutionData` in `MemoryAccess` (Vice keeps the requirements of IDs 63–65 in entries 1, 15 and 29; with the Panjyamon patch, 63 uses requirement entry 48 and path entry 62). Digimon are matched by name, because mods reuse IDs.
- **Game version:** the setting "Game version" is auto detect (default) or manual (`AutoDetectGameVariant`; manual lets the user pick Original or Vice with its patches). With auto detect on, `LiveMemoryReader` recognizes `GameVariant` by the names of IDs 62 and 63 (`EvolutionData.GetGameVariant`) before it reports the connection, and saves it so the last played version is used without a connection. Unknown names keep the current version; with auto detect off it does nothing.
- **User settings:** `UserConfigurationManager` saves to `%AppData%\DW1Tool\userconfig.json`, never the install directory (Velopack replaces it on update). Tests pin `GameVariant` in `TestSetup`.
- **Evo Tree** gets its paths and winner from the engine (`EvolutionPathProvider` and `SpecialEvolutionProvider` in `Evolution.Calculator.Core/EvolutionPaths`, `ServiceRelay`), and the positions and lines from `EvolutionTreeLayout` in `Frontend.Common`; never duplicate evolution data or rules in the frontend.
- **Memory access:** `LiveMemoryReader.Instance` finds the emulator; `PsxRam` locates RAM base by signature scan (page-aligned matches only: DuckStation also holds leftover partial copies); the US ROM is recognized by a name in the game program (there before a save is loaded), while connecting waits for valid stats; `ProcessMemory` wraps Read/Write. → **skill: `memory-values`** before adding a reader.
- **Item Spawns** (desktop app only): nothing about places or items is stored in the app. `ItemSpawns` checks the current screen every second and reads its area name and items only when it changed, because the game only places items on entering a screen; `ItemSpawnScript` follows the script the game runs on entering a screen and adds up the chance of every item. Only the script of the current area is loaded, and old scripts leave bytes behind it, so follow the commands and never search for bytes. The left menu must stay lower than the page, or it sticks out (`ButtonWidth` in `App.xaml`).
- **WPF frontend:** MVVM, no framework magic. `BaseViewModel` (`INotifyPropertyChanged` + `SetField<T>`, in `Frontend.Common`); commands are `CommandHandler` / `RelayCommand<T>`; windows opened by caller (`new Window`, `new ViewModel(window)`, set `DataContext`, `Show()`). NAudio for sound. Number inputs in both frontends empty on focus and only pass a valid value on when they lose focus; otherwise the original value comes back (`ClearOnFocusBehavior`, `NumberField.razor`). → **skill: `wpf-styles`** for Style/DataTemplate conventions; **skill: `cheatsheet-values`** for cheat-sheet inputs/locking.

## Deliberate simplicity — do NOT "improve" these

Intentionally avoids abstraction. **No DI containers, service interfaces, IoC, or navigation abstractions.** `IHost` only resolves `MainWindow` at startup; `EvolutionCalculatorModule.RegisterServices()` is intentionally empty.

- **Singletons** for core services (`EvolutionCalculator.Instance`, `LiveMemoryReader.Instance` — `Lazy<T>` + private ctor).
- **Static classes** for cross-cutting concerns (`ServiceRelay`, `UserConfigurationManager`, EventHubs, `MusicPlayer`, `SoundService`).
- **Direct `new`** for ViewModels and `UserControl`s. **Static mutable state** (`Session.HistoricEvolutions`) kept simple; tests clear it.

## Conventions that must not be violated

1. **File-scoped namespaces.**
2. **`sealed` by default** unless designed for inheritance.
3. **Primary constructors** where natural.
4. **`field` keyword** for semi-auto properties — no hand-written backing fields.
5. **Braces always** on `if`/`else`/`else if` — never single-line `if (x) return;`.
6. **`else`/`else if`/`catch`** directly after the closing `}`, no blank line.
7. **No trailing blank line** at end of file.
8. Nullable enabled; constants `UPPER_SNAKE_CASE`; private fields `_camelCase`.
9. **Explicit `using`s** in `Frontend.WPF`, `Frontend.Common` and `Evolution.Calculator.Core`; `Shared`, `MemoryAccess` and `Frontend.Web` use `ImplicitUsings`.
10. New `MemoryValueSyncBase` subclasses **must** provide an `Empty` Null Object and a default in `LiveMemoryReader` (→ skill `memory-values`).

### Tests

NUnit 4 + **Shouldly** (`result.ShouldBe(...)`, never `Assert.AreEqual`). `[TestFixture] sealed`; methods `Method_ShouldExpected_WhenCondition`; AAA comments. Use `DigimonBuilder` + an inner `SetupBuilder` for the SUT. **`SetupBuilder` ctor must `Session.HistoricEvolutions.Clear()`** (static-state bleed). Exceptions: `Action act = () => …; act.ShouldThrow<T>();`. Memory readers: use `FakeRam`. Code that needs a live connection: derive from `ConnectedEmulatorTestBase`, which runs the real reader against the `FakeEmulator` helper process (`[Category("Emulator")]`, ~30s; skip with `--filter "TestCategory!=Emulator"`). `TestSetup` (Frontend.WPF.Tests) isolates the suite: `SoundOutputFactory` gives a silent `FakeSoundOutput`, `UserConfigurationManager.ConfigFilePath` points at a test file, and an `App` runs on its own thread so views find their resources. `ViewTests` picks up new views by itself and fails on missing resources or broken bindings. Website components: derive from `WebTestBase` (`Frontend.Web.Tests`), which renders them with bUnit and an empty browser storage. Use `UiThread` in STA tests that wait for UI updates. Known bugs get a test for the correct behavior with `Ignore = "Known issue: …"`; remove the ignore when fixing.

## Skills

Invoke before doing the matching task — they hold the detailed conventions:

- **`wpf-styles`** — adding/editing any WPF `Style`, `DataTemplate`, or `ResourceDictionary`.
- **`memory-values`** — adding/modifying a DuckStation memory reader.
- **`cheatsheet-values`** — adding/changing cheat-sheet fields, value locking, or input behaviors.

## Working principles

Bias to caution over speed; use judgment on trivial tasks.

1. **Think before coding.** State assumptions. If multiple interpretations or a simpler approach exist, say so *before* building. If unclear, stop and ask.
2. **Simplicity first.** Minimum code that solves the problem — no speculative features, abstractions, config, or error handling for impossible cases. If 200 lines could be 50, rewrite. Ask: "would a senior call this overcomplicated?" Build the dumbest thing that works; add machinery only against failure modes you can name and have seen.
3. **Surgical changes.** Touch only what the request needs; match existing style; remove only the orphans your change created; mention (don't delete) unrelated dead code.
4. **Goal-driven.** Turn the task into a verifiable check (a test, a repro, "tests pass") and loop until it holds. State a brief plan for multi-step work. If you can't verify locally, say so plainly.

## License

© 2026 Ginoshie — non-commercial use only; modification, redistribution, or reuse of the source in other projects is prohibited.
