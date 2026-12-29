# CLAUDE.md

Guidance for working in this repo. Keep it terse; move task-specific procedure into skills (see **Skills** below).

## Maintaining this file

- **Update in the same turn** you change anything documented here (architecture, layering, a convention, a build/run/test command) — unprompted. The doc edit is part of the change.
- When the user corrects a convention, record it here (or in the relevant skill) the same turn. Verify prose against code when they might disagree.

## Project overview

**DW1 Tool**, a companion desktop app for Digimon World 1 (PS1) — **.NET 10 / WPF, Windows-only**. Calculates evolution outcomes, reads live game state from the **DuckStation** emulator via process-memory (Win32 P/Invoke), bundles tools (Digi-Wiki, Tamer Vision overlay, cheat sheet, music player). Ships via **Velopack** auto-updater. A website variant, `Frontend.Web` (Blazor WebAssembly on Cloudflare Pages), has the parts that need no emulator: calculator, evolution tree and wiki. Version in [`Version.props`](DigimonWorldNet6/Version.props); the website has its own, the newest one in its release notes ([`ReleaseNotes.cs`](DigimonWorldNet6/Frontend.Web/ReleaseNotes.cs), `/about` shows them).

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
- **Shared assets** live in `Frontend.Common` (`Images`, `Fonts`, `Music`, `SFX`). `Frontend.WPF.csproj` embeds them under the same names, so XAML keeps using `/Images/...`. Wiki pictures: `Images/Wiki/<Topic>/`. `Images/Web` is only for the website, and the desktop app does not embed it: a smaller WebP copy of every Digimon picture, the menu icons with their frames, and the icons of the installed site. The build copies what the site uses into `Frontend.Web/wwwroot` (git-ignored, list in `Frontend.Web.csproj`). File names must match the code in exact case, because the web server is case-sensitive. New wiki topics also go in `WikiCatalog`, which the website uses.
- **Texts used by both frontends** are constants in `Frontend.Common/Constants`, never typed in a screen: titles in `UiText` (also the name of the tool, `TOOL_NAME`), stat names in `StatLabel`, names of wiki topics and links in `WikiLabel`, the about and credits texts in `AboutText`, tooltips and narrator texts in their own classes. A text only one frontend uses can stay in its screen. Texts say plainly what the page shows or what to do, also those of Andromon; no jokes, and never "I" in windows and on cards.
- **Website:** it takes the style (colors, borders, font, images) and the content of the desktop app, but has its own website layout for phone to large monitor. No inline styles or scripts: a strict security policy blocks them. The contact form has the only server code, `functions/api/contact.js`, which runs on Cloudflare and not with `dotnet run`. It can be installed on a phone and works offline; what the browser stores is in `service-worker.published.js`, and the worker does nothing with `dotnet run`. Rules, hosting and known traps are in `docs/web-variant-design.md`; read it before changing `Frontend.Web`.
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
- **Drawn icons** (menu, `Icons/Items/Misc`) are pixel art of about 48 pixels wide (80 for one with many details, like the Digivice) with a black outline, flat colors and hard edges; a new one must look the same.
- **Menu icons:** `Icons/Menu/Animations/<name>` has the 24 frames that `MenuIconAnimationBehavior` plays while the mouse is over a menu button. They are the original icons with only some parts moving, so keep them looking like the still icon of the button. The website has them too, all frames of an icon in one image: `Images/Web/Menu`.
- **Digi-Radar** (desktop app only) is the page for what is on the screen the player is on. It shows the items on the ground and the items that can appear there; other map features go there too. Both are also on a picture of the screen: `ScreenMap` reads it from the game's memory (parts of 128x128 pixels with a palette, so the app stores no pictures) together with the camera, which gives the place of a tile and of the player on the picture. The game moves everyone 20 times per second, and the positions are read 60 times per second to find every step in time (`ScreenMap.UpdatePositions`) and the picture once, and the markers on the map move along instead of being made again. While a screen loads, the parts have an empty pointer; the page keeps the previous picture until all of them are there. The icons and names glide between two positions (`GlideBehavior`), a name moves down when another one is in its place, and the player is half transparent in front of a Digimon. The game is read on another thread than the page uses, so what belongs together goes in one object that never changes (`ScreenPicture`). `ScreenMap` also gives the other Digimon on the screen (hostile or not). A recruit is called `* Name *`, on the map and in the list. The list "Enemies" only has the Digimon that the script places as an enemy (`IsEnemy`); a friendly one is only on the map, and in the city (screens 168 to 218, the Green Gym and the Arena Lobby) also in the list "Residents" (`ScreenDigimon.Residents`). `EnemyMoves` gives the moves of everyone on the map and whether the partner can learn them, by the rules the game uses after a battle: the move is in the list of the partner and fits one of its specialties, and its chance depends on the place of that specialty. Finishers (ID 58 and up) cannot be learned. On the page the ones that can be learned are green with the chance, known ones have a check mark, and the others are transparent. A recruit only shows moves when it can be fought (`Recruit.Fights`) and has not joined. Their icons are found by name; `Icons/Digimon/Wild` has the ones that cannot be raised, which are the 16x16 sprites of the game, 4 times as large (all our Digimon icons come from that set; Meteormon and Master Tyrannomon are not in it and are recolored, Market Manager, Tinmon and Analogman are drawn after their models), and a Digimon without an icon gets a red dot. The player is `Icons/Map/tamer-icon.png`, from the same set. In a battle (`GameState`) the game reuses this memory, so nothing is updated until it is over. On the map and in the lists an item icon is solid when the item lies there and 50% transparent when it can appear, without a ring or background. What the page shows can be chosen in the settings (`DigiRadarConfig`); everything on the map has such a setting; hidden items, recruits, residents and enemies are also left off the map, where every other friendly Digimon counts as a resident, and a learned move counts as learnable. Nothing about places or items is stored in the app, except the icons in `Icons/Items/ById` (taken from the game, named by item ID). `ItemSpawns` reads the 11 slots for items on the ground every second (255 is empty). It reads the area name and the possible items only when the screen changed, because the game only decides that on entering a screen (a save state on the same screen counts as a new one, seen by a jump of the play time: `ScreenScripts.FollowPlaytime`). The items of a new screen are read before its picture is loaded, so they are only on the map when both are of the same screen; `ItemSpawnScript` follows the script the game runs on entering a screen and adds up the chance of every item. `ScreenDigimon` does the same for the Digimon: `DigimonSpawnScript` follows the section of the screen in the script that places them, once for every hour, with the chance when the game rolls a number, and `RecruitScript` goes through the whole script of the screen and finds the triggers (200 + Digimon ID) that are set when a Digimon joins the city. `ScreenScripts` reads both scripts, and `GameScript` knows the commands and their lengths. Only the script of the current area is loaded, and old scripts leave bytes behind it, so follow the commands and never search for bytes: a text can look like a command. The left menu must stay lower than the page, or it sticks out (`ButtonWidth` in `App.xaml`).
- **WPF frontend:** MVVM, no framework magic. The pages of the menu slide in and out (`Controls/SlidingPage`): `NavigationLeftPaneViewModelComponent` gives every page the place of its button in the menu, so change those numbers with the order of the buttons. The button of the open page is raised (`NavigationButtonFrameStyle`). The speed is a setting (`GeneralConfig.SlideSpeed`). The main window is transparent, which makes drawing slower the larger it is, so a closed pane takes no space in it (`PaneIsClosed`). `BaseViewModel` (`INotifyPropertyChanged` + `SetField<T>`, in `Frontend.Common`); commands are `CommandHandler` / `RelayCommand<T>`; the settings window has one row per setting, with the sizes in `ConfigurationSectionDimensions` and the `Configuration…Style`s for rows, labels and buttons, so a new setting uses those, and the window grows with its longest section (every button must be visible, which a test checks); its view model holds the choices and only `SaveConfiguration` applies them and closes the window; windows opened by caller (`new Window`, `new ViewModel(window)`, set `DataContext`, `Show()`). NAudio for sound. Number inputs in both frontends empty on focus and only pass a valid value on when they lose focus; otherwise the original value comes back (`ClearOnFocusBehavior`, `NumberField.razor`). → **skill: `wpf-styles`** for Style/DataTemplate conventions; **skill: `cheatsheet-values`** for cheat-sheet inputs/locking.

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
