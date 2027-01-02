# Plan: emulator link on Android (AYN Thor)

**Goal:** the game runs in RetroArch on the main screen of the Thor, and DW1 Tool on the second screen shows live data, as close to the desktop app as possible.

**Status:** phases 0 to 2 and the setup screen are done and work on a virtual phone with two screens. The app still has to be tried on a real Thor.

```
RetroArch (PCSX ReARMed or Beetle PSX)  <-- UDP, port 55355 -->  DW1 Tool for Android
```

Everything runs on the Thor. There is no remote service, and no data leaves the device.

## Decisions

| Decision | Why |
| --- | --- |
| **An app of its own, not the website** | RetroArch freezes the game while another window has the focus, and a website always takes it when it is touched. An app can leave the focus with the game (`FLAG_NOT_FOCUSABLE`). As an app is needed anyway, its screens are made for the small second screen. |
| **Same logic as the desktop app** | The view models move from `Frontend.WPF` to `Frontend.Common`, so both apps follow the same rules. Only the screens are new. |
| **Avalonia** | C# and XAML like WPF. The screens are in `Frontend.Handheld`, which also runs on Windows for tests, and `Frontend.Android` is the app around them. |
| **RetroArch with PCSX ReARMed or Beetle PSX** | The player chooses. Both give the 2 MB of game memory for reading and writing. Android does not let an app read the memory of DuckStation. |
| **Made for touch, without a keyboard** | The keyboard of Android needs the focus, and that would stop the game. Numbers are changed with buttons, or with a number pad of the app itself. |
| **No wiki, music or sliding panes** | The screen is small, the website already has the wiki, and the music is 199 MB of copyrighted files. |
| **The app downloads RetroArch, and does not include it** | It is 230 MB, so every update of the app would be that large too. The download is only needed once, and the player always gets the newest build. |
| **RetroArch keeps the settings of the player** | Their buttons must work, also when the app starts the game. So the player turns on Network Commands, because no other app can change that setting. |
| **The player chooses the start page** | On both apps. The desktop app has it in the general settings. |

## Phase 0: does it work at all?

### Results (virtual phone with Android 17, 29 December 2026)

| Checked | RetroArch 1.22.2 (current release) | Nightly build of 29 December 2026 |
| --- | --- | --- |
| Game runs with PCSX ReARMed | Yes, without a BIOS file | Yes, without a BIOS file |
| Network commands | **No**, left out of the Android version | Yes |
| Right values | - | Yes: the addresses of DuckStation, and the same stats as on the status screen of the game |
| Changing values | - | Yes: the game showed the new HP and offense |
| Memory card of DuckStation | - | Works, renamed to `<name of the game file>.srm` |
| Game goes on while the website is visible | Not tested apart | Yes |
| Game goes on while the website in Chrome has the focus | **No** | **No**, it goes on after touching the game |
| Game goes on while the website is touched in an app without focus | Not tested | **Yes**, and the focus stays with the game |

"Pause Content When Not Active" makes no difference: RetroArch for Android always pauses without the focus.

**Speed** (from Windows to the virtual phone; on the Thor itself it can be different):

| Read | Time |
| --- | --- |
| One answer, from 2 bytes up to 16 KB | about 20 ms |
| 40 small blocks, asked at once | about 21 ms |
| All 2 MB | about 1.2 seconds, without the 2 seconds of waiting for one lost answer |

- RetroArch seems to answer once per frame, so ask everything at once and never one after the other.
- 16 KB is the most for one block. More than about 48 KB at once loses answers, and with 40 KB at once it still happens now and then. So ask again after a short wait.
- No stutter was measured: 60 frames per second without reading, with 10 KB once per second, with 10 blocks 56 times per second, and with 40 KB 43 times per second.
- 56 times per second is enough for the positions of the Digi-Radar, which change 20 times per second.

## Phase 1: the link

- `LiveMemoryReader` gets its memory from an `EmulatorSource`: a Windows process for the desktop app, or RetroArch over UDP.
- The readers expect an answer at once. So the link keeps a copy of the memory, and refreshes only the parts that are read.

## Phase 2: the screens

In this order: Tamer Vision, calculator with evolution tree, Digi-Radar, cheat sheet, settings with the start page.

### Checked on the virtual phone (30 December 2026)

- The app shows the live stats, the evolution tree of the partner, and the player walking on the map of the Digi-Radar. A changed Max HP arrives in the game.
- Touching the app leaves the focus and the buttons with the game, which goes on. **After opening the app, the game has the focus again once it is touched**, so the game must be tapped once.
- The ROM is chosen with the file picker of Android and remembered. It is read on another thread: on a slow device that takes seconds, and Android calls an app that blocks for 5 seconds "not responding".
- Not possible yet: a `.chd` file for the Digi-Radar. The rest of the app does not need the file.

## The setup screen

It opens by itself while something is missing, and later with the red bar at the top or the settings.

1. **Install RetroArch**, or update it when it is older than the build of 29 December 2026. The app says that it is a beta version and checks that the file is signed by RetroArch, and Android asks to confirm.
2. **Allow file access**, a setting of Android that only the player can turn on.
3. **Turn on Network Commands** in RetroArch, and restart it. The app sees it when RetroArch answers.
4. **Install the PlayStation core**, PCSX ReARMed or Beetle PSX. RetroArch downloads it when the app asks for it.

After that, the player starts the game in RetroArch or with "Start game". That button only gives the ROM and the core, moves the app to the second screen, and never closes a game that is open.

### Checked on the virtual phone (30 December 2026)

- The installation on a phone without RetroArch.
- The update from RetroArch 1.22.2 with changed buttons and volume: the settings file is the same after the update, and "Start game" uses it. RetroArch only converts a few lines of it to its new version.
- Cancelling the installation: the download is kept for the next try.
- After an update of the app, the setup does not come back.

### Good to know

- RetroArch refuses a core from the folder of another app, so its own menu has to download it. The app does that with the network command `MENU`.
- That menu changes: the build of 29 December has groups for the consoles, the one of a day later has categories around them. The app looks for the names, so it finds both. When it does not find the core, it tells how to do it by hand.
- Dated nightly builds are removed after about two weeks, so the app cannot always install the same one.
- Network Commands only starts after a restart of RetroArch. Choose Quit in its main menu, which also saves the setting.
- The app knows the two entries of the menu that it needs in every language of RetroArch (`RetroArchMenuText`, taken from the folder `intl` of its source code). The groups below them are always in English. Checked in English, Dutch, Finnish, Japanese, Arabic and Russian, and with the menu styles glui, ozone, xmb and rgui. After a changed translation, the app tells how to install the core by hand.
- Beetle PSX (checked with the build of 2 January 2027): the game runs without a BIOS file and the memory is at the same addresses. It only opens a CHD file: with BIN, CUE, IMG or ISO it says "Could not load into memory", the screen stays black and RetroArch no longer answers. That is a mistake in the core on Android ([issue 1060](https://github.com/libretro/beetle-psx-libretro/issues/1060)). Try it again with a newer build, and then change the text of the setup.
- RetroArch keeps saves in a folder for each core (`saves/PCSX-ReARMed`, `saves/Beetle PSX`), so the save of one core is not there in the other until the player copies it.
- Once a core is installed, the menu "Load Core" also has a group "Emulator", and that list still comes back for a moment after "Download a Core" is opened.
- The core SwanStation, made from DuckStation, also gives its memory, byte for byte the same as PCSX ReARMed. The user can start the game with it in RetroArch, but it needs a BIOS.

### DuckStation for Android (checked with build 12914, 30 December 2026)

There is no live link possible. Android does not let an app read the memory of another one, and DuckStation has no way to ask for it: the GDB server of the Windows version (`EnableGDBServer`, port 2345) is left out of the Android version. The setting can be imported with "Transfer Data", but nothing reads it.

What is possible for its users:

- Play in RetroArch with SwanStation or PCSX ReARMed, with their memory card.
- Not built: the app could read the save states, when the user moves their folder to shared storage. That only gives the values of the moment of the last save state, and nothing can be changed.
- "Threaded video" freezes RetroArch for seconds on the virtual phone. Turn it off there before testing.

## Phase 3: first release

- Try it on a real Thor for half an hour of playing, also after the device was asleep. **Do not release before this passes.**
- When there is a RetroArch release after 1.22.2, let the setup screen install that one instead of a nightly build.
- A page on the website with the download button and the steps to install the app. The app does the rest.

## Security

- The app only talks to RetroArch on the device itself (`127.0.0.1`), and opens no port of its own.
- RetroArch opens its port on every network by default, so other devices on the same network can control it too. The app and the help say to use it only on a network you trust. The setting `network_cmd_bind_address` can limit it to the device, but it is not in the menu of RetroArch.
- A core must be installed with the core downloader of RetroArch. A loose file without its signature gives a warning.

## Risks

| Risk | Found in | What then |
| --- | --- | --- |
| The Thor handles the focus in another way than the virtual phone | Phase 0, Thor user | Look for another kind of window, or show the data on a second device |
| The network commands change or disappear in a next RetroArch | Phase 3 | Name the versions that work |
| Android stops the app in the background | Phase 2 | Ask the player to turn off battery saving for it |
| A next nightly build has another menu or a mistake | Always | The app looks for names and explains the steps by hand; test the setup again before every release |
| Players find the setup too hard | Phase 3 | Steps with pictures |
| Google blocks apps of unknown developers (worldwide planned for 2027) | Phase 3 | Verify the developer with Google |

## Needed from the owner

- A Thor user who tries the app.
- For phase 3: whether to verify as a developer with Google, and a safe place for the signing key.
