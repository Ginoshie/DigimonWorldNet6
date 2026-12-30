<a name="readme-top"></a>

<div align="center">

<a name="image-banner"><img src="../../docs/readme/banner.png" alt="The Digimon World logo, with Agumon on the left and Greymon on the right" width="100%" /></a>

### DW1 Tool for Android

**A companion app for Digimon World 1 on handhelds with two screens, like the AYN Thor.**

**Play the game on one screen and see everything about it on the other.**

[![Latest release](https://img.shields.io/github/v/release/Ginoshie/DW1Tool-Android?label=version&style=flat-square&labelColor=2E3841&color=4A9FC5)](https://github.com/Ginoshie/DW1Tool-Android/releases/latest)
[![App downloads](https://img.shields.io/badge/dynamic/regex?url=https%3A%2F%2Fimg.shields.io%2Fgithub%2Fdownloads%2FGinoshie%2FDW1Tool-Android%2FDW1Tool-Android.apk.json&search=%22value%22%3A%22%28%3F%3Cn%3E%5CS%2B%29&replace=%24%3Cn%3E&label=app%20downloads&style=flat-square&labelColor=2E3841&color=4A9FC5)](https://github.com/Ginoshie/DW1Tool-Android/releases)
<a name="image-platform"><img src="https://img.shields.io/badge/platform-Android-4A9FC5?style=flat-square&labelColor=2E3841" alt="Platform: Android" /></a>

<a href="https://github.com/Ginoshie/DW1Tool-Android/releases/latest/download/DW1Tool-Android.apk"><img src="../../docs/readme/theme-button-app.png" alt="Download the app" /></a>

Also available: [Windows app](../Frontend.WPF/README.md) · [Website](../Frontend.Web/README.md) · [All versions](../../README.md)

<a href="#installation"><img src="../../docs/readme/theme-nav-installation.png" alt="Installation" /></a>&nbsp;&nbsp;
<a href="#uninstallation"><img src="../../docs/readme/theme-nav-uninstallation.png" alt="Uninstallation" /></a>&nbsp;&nbsp;
<a href="#features"><img src="../../docs/readme/theme-nav-features.png" alt="Features" /></a>

<a href="#feedback"><img src="../../docs/readme/theme-nav-feedback.png" alt="Feedback" /></a>&nbsp;&nbsp;
<a href="#license"><img src="../../docs/readme/theme-nav-license.png" alt="License" /></a>

</div>

<br /><br /><a name="installation"></a>

<h3 align="center"><a name="image-theme-head-installation"><img src="../../docs/readme/theme-head-installation.png" alt="Installation" /></a></h3>

You need:

- A handheld with two screens and Android 11 or newer. The app is made for the AYN Thor.
- Your own ROM of Digimon World: the US version, with or without the Vice mod (2.1 or newer). The European and Japanese versions do not work.

**1.** Download [**DW1Tool-Android.apk**](https://github.com/Ginoshie/DW1Tool-Android/releases/latest/download/DW1Tool-Android.apk) on your handheld. Older versions are on the [release page](https://github.com/Ginoshie/DW1Tool-Android/releases).

**2.** Open the file. Android may ask if your browser can install apps. Allow this and choose **Install**.

**3.** Open **DW1 Tool** on the second screen. The first time, it helps you to connect RetroArch, the emulator the app works with:

<p align="center"><a name="image-android-setup"><img src="../../docs/readme/android-setup.png" alt="The setup screen with the four steps, all of them done" width="480" /></a></p>

| Step | What happens |
|---|---|
| Install RetroArch | The app downloads RetroArch from its official website. This is a **beta version**, because the current stable version can't share the game with other apps. If you already have an older RetroArch, it is updated and keeps your buttons, saves and other settings. |
| Allow file access | Android asks if RetroArch can open your files, so it can find your ROM. |
| Turn on Network Commands | You turn on this setting in RetroArch yourself. The app tells you where to find it. |
| Install the PlayStation core | The app lets RetroArch download the part that plays PlayStation games. |

Steps that are already done are skipped.

**4.** Start the game in RetroArch like you are used to, or choose your ROM and tap **Start game** in the app. Both use your own RetroArch settings. Load your save, and the app connects within a few seconds. Enjoy! 🥳

**Good to know**

- With Network Commands on, other devices on your network can control RetroArch too. Only play on a network you trust.
- Is your RetroArch from the Play Store or another store? Then it can't be updated. Make a copy of your saves and settings, remove it, and let the app install the right version.
- DuckStation for Android is not supported, because it does not let other apps read the game.
- To update the app, download the newest version and install it over the old one. Your settings stay.

<br /><br /><a name="uninstallation"></a>

<h3 align="center"><a name="image-theme-head-uninstallation"><img src="../../docs/readme/theme-head-uninstallation.png" alt="Uninstallation" /></a></h3>

Hold the icon of **DW1 Tool** and choose **Uninstall**. RetroArch, your saves and your ROM stay on your device.

<br /><br /><a name="features"></a>

<h3 align="center"><a name="image-theme-head-features"><img src="../../docs/readme/theme-head-features.png" alt="Features" /></a></h3>

<p align="center">
<a href="#tamer-vision"><img src="../../docs/readme/theme-tile-tamer-vision.png" alt="Tamer Vision" width="266" /></a>
<a href="#digi-radar"><img src="../../docs/readme/theme-tile-digi-radar.png" alt="Digi-Radar" width="266" /></a>
<a href="#evo-tree-helper"><img src="../../docs/readme/theme-tile-evo-tree-helper.png" alt="Evo Tree Helper" width="266" /></a>
<a href="#evolution-calculator"><img src="../../docs/readme/theme-tile-evolution-calculator.png" alt="Evolution Calculator" width="266" /></a>
<a href="#cheat-sheet"><img src="../../docs/readme/theme-tile-cheat-sheet.png" alt="Cheat Sheet" width="266" /></a>
</p>

<br /><a name="tamer-vision"></a>

<h4 align="center"><a name="image-theme-title-tamer-vision"><img src="../../docs/readme/theme-title-tamer-vision.png" alt="Tamer Vision" /></a></h4>

See the exact numbers the game does not show you, live while you play: care mistakes, hunger and poop timers, tiredness, energy and the next evolution. Don't want spoilers? Hide the evolution, blur it, or turn it into a guessing game.

<p align="center"><a name="image-android-tamer-vision"><img src="../../docs/readme/android-tamer-vision.png" alt="Tamer Vision shows the profile and stats of Agumon" width="480" /></a></p>

<p align="center"><a href="#features"><img src="../../docs/readme/theme-back.png" alt="Back to features" /></a></p>

<br /><a name="digi-radar"></a>

<h4 align="center"><a name="image-theme-title-digi-radar"><img src="../../docs/readme/theme-title-digi-radar.png" alt="Digi-Radar" /></a></h4>

A live map of the screen you are on, with the items, recruits, residents and enemies that can be there and where everyone is right now. You can also look at every other screen of the game. The Digi-Map shows how the screens of an area are connected.

The Digi-Radar reads this from your ROM: a BIN, IMG or ISO file. A CHD file does not work here.

<p align="center">
<a name="image-android-digi-radar"><img src="../../docs/readme/android-digi-radar.png" alt="The Digi-Radar shows the player and the Digimon in File City" width="320" /></a>
<a name="image-android-digi-map"><img src="../../docs/readme/android-digi-map.png" alt="The Digi-Map shows all screens of File City" width="320" /></a>
</p>

<p align="center"><a href="#features"><img src="../../docs/readme/theme-back.png" alt="Back to features" /></a></p>

<br /><a name="evo-tree-helper"></a>

<h4 align="center"><a name="image-theme-title-evo-tree-helper"><img src="../../docs/readme/theme-title-evo-tree-helper.png" alt="Evo Tree Helper" /></a></h4>

All evolutions of your current Digimon, with what each of them still needs. Green requirements are met, and the green score is the Digimon you will get.

<p align="center"><a name="image-android-evo-tree"><img src="../../docs/readme/android-evo-tree.png" alt="The Evo Tree shows the six evolutions of Agumon" width="480" /></a></p>

<p align="center"><a href="#features"><img src="../../docs/readme/theme-back.png" alt="Back to features" /></a></p>

<br /><a name="evolution-calculator"></a>

<h4 align="center"><a name="image-theme-title-evolution-calculator"><img src="../../docs/readme/theme-title-evolution-calculator.png" alt="Evolution Calculator" /></a></h4>

The stats of your Digimon are filled in while you play, and Jijimon tells you what it will become. You can also fill in your own numbers.

<p align="center"><a name="image-android-calculator"><img src="../../docs/readme/android-calculator.png" alt="The Evolution Calculator with the stats of Agumon" width="480" /></a></p>

<p align="center"><a href="#features"><img src="../../docs/readme/theme-back.png" alt="Back to features" /></a></p>

<br /><a name="cheat-sheet"></a>

<h4 align="center"><a name="image-theme-title-cheat-sheet"><img src="../../docs/readme/theme-title-cheat-sheet.png" alt="Cheat Sheet" /></a></h4>

Change stats, techniques, recruited Digimon, items and more while you play. Tap the lock next to a value, so the game can't change it back. Preset buttons do the common things in one tap.

<p align="center"><a name="image-android-cheat-sheet"><img src="../../docs/readme/android-cheat-sheet.png" alt="The Digimon page of the Cheat Sheet, with preset buttons and stats" width="480" /></a></p>

<p align="center"><a href="#features"><img src="../../docs/readme/theme-back.png" alt="Back to features" /></a></p>

<br /><br /><a name="feedback"></a>

<h3 align="center"><a name="image-theme-head-feedback"><img src="../../docs/readme/theme-head-feedback.png" alt="Feedback" /></a></h3>

Do you have an idea or a suggestion? Post it in the [ideas discussion](https://github.com/Ginoshie/DigimonWorldNet6/discussions/4).

<br /><br /><a name="license"></a>

<h3 align="center"><a name="image-theme-head-license"><img src="../../docs/readme/theme-head-license.png" alt="License" /></a></h3>

© 2026 Ginoshie. All rights reserved.

This project is licensed for **non-commercial use only**. You may use the application, but you may not:
- Use it commercially
- Modify or reuse the source code
- Redistribute it

See the [LICENSE](../../LICENSE) file for the full terms.

<br />

<p align="center"><a href="#readme-top"><img src="../../docs/readme/theme-back-to-top.png" alt="Back to top" /></a></p>