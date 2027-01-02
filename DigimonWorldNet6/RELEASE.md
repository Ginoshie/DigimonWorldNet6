# Release Instructions

## Automatic (GitHub Actions)

Write the notes for the release in `RELEASE_NOTES.md` (first line `# <version>`, which the workflow checks against `Version.props`; the "Comments and suggestions" footer is added automatically), set `AppVersion` in `Version.props` and push. Then start the workflow by hand: GitHub, Actions tab, "WPF CD", "Run workflow" on main (or `gh workflow run release.yml`). It never starts by itself, and the release creates the tag. If the version is already released, or lower than the latest release, the run stops (so a forgotten version bump is caught); tick "Overwrite" to skip that check, delete an existing release of that version and its tag first, and release anyway (its old discussion stays, a new one is made).

`.github/workflows/release.yml` takes the version from `Version.props`, runs the tests, publishes, downloads the previous release (for delta packages), packs with Velopack and publishes the GitHub release (named `DW1 Tool <version>`, with only the version as its tag), sets its notes from `RELEASE_NOTES.md` and creates its discussion (category General, with the same name). It uses the built-in `GITHUB_TOKEN`, so no token is needed. The manual steps below do the same by hand.

## DW1 Tool for Thor

The Thor app (it used to be called the Android app, and the repository and the file still have that name) has its own version, and its releases are in a repository of their own, [DW1Tool-Android](https://github.com/Ginoshie/DW1Tool-Android), because GitHub has only one list of releases per repository. The code stays here. That repository only has the README of the app with its pictures and the workflow "Thor CD", which builds the main branch of this one.

Set `ApplicationDisplayVersion` in `Frontend.Android/Frontend.Android.csproj`, write `Frontend.Android/RELEASE_NOTES.md` (first line `# <version>`), push, and start the workflow by hand (or `gh workflow run release.yml --repo Ginoshie/DW1Tool-Android`). It runs the tests and builds and signs the APK at the same time, and when both succeed it publishes the release `DW1 Tool for Android <version>` with the tag `<version>` and the file `DW1Tool-Android.apk`. "Overwrite" replaces the release of the same version.

The notes have the same style as those of the desktop app (`# Changes`, a `##` section for each page, and `## Fixes`), and the workflow adds the "Comments and suggestions" footer. The release also gets a discussion of its own in that repository (category General, with the same name). After "Overwrite", the old discussion stays and a new one is made.

### Signing key (only once)

Android only installs an update when it is signed with the same key. **Without this key and its password, players must remove the app before they can install a new version**, so keep a copy of both in a safe place, and never in the repository.

Make the key. It asks for a password:

```powershell
& "C:\Program Files\Android\openjdk\jdk-21.0.13.1\bin\keytool.exe" -genkeypair -keystore "$HOME\dw1tool.keystore" -alias dw1tool -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=DW1 Tool"
```

Put the key in the secrets of the repository with the releases:

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("$HOME\dw1tool.keystore")) | gh secret set ANDROID_KEYSTORE --repo Ginoshie/DW1Tool-Android
```

And the password, which it asks for:

```powershell
gh secret set ANDROID_KEYSTORE_PASSWORD --repo Ginoshie/DW1Tool-Android
```

## Manual

## Prerequisites

- Install the Velopack CLI: `dotnet tool install -g vpk`
- Ensure `Version.props` contains the correct version number

## Steps

### 1. Update the version

Edit `Version.props` and set the new version:

```xml
<AppVersion>1.4.0</AppVersion>
```

### 2. Publish the application

Publish via Rider as usual to `C:\DW1 Tool` (framework-dependent), or via command line:

```powershell
dotnet publish Frontend.WPF/Frontend.WPF.csproj -c Release --self-contained false -o "C:\DW1 Tool"
```

### 3. Pack with Velopack

```powershell
vpk pack --packId DW1Tool --packTitle "DW1 Tool" --packVersion 1.4.0 --packDir "C:\DW1 Tool" --mainExe Frontend.WPF.exe --icon "C:\git\DigimonWorldNet6\DigimonWorldNet6\Frontend.WPF\Images\Misc\app-icon.ico" --framework net10.0-x64-desktop --outputDir "C:\DW1Tool-Releases"
```

> **The releases output dir must be OUTSIDE `--packDir`.** `vpk pack` bundles everything inside `--packDir` into the package, so if the releases folder lives under `C:\DW1 Tool` it nests every previous package into the new one — the package balloons to hundreds of MB / GB and compounds each release. Keep the app in `C:\DW1 Tool` and the releases in a separate `C:\DW1Tool-Releases`. Also always pass `--outputDir` explicitly: without it `vpk pack` writes to a `Releases` folder relative to the current directory, which both lands in the wrong place and misses the previous `.nupkg` (no delta). The `--outputDir` here must match the one in the upload step and hold the previous version's `.nupkg`.

This generates files in the `Releases` folder:
- `DW1Tool-Setup.exe` — Installer for new users
- `DW1Tool-1.4.0-full.nupkg` — Full update package
- `DW1Tool-1.4.0-delta.nupkg` — Delta update package (only if a previous version exists locally)
- `RELEASES` — Manifest file

### 4. Upload to GitHub

**Option A: Create a new release and upload automatically**

```powershell
vpk upload github --repoUrl https://github.com/Ginoshie/DigimonWorldNet6 --tag 1.4.0 --releaseName "DW1 Tool 1.4.0" --token YOUR_GITHUB_TOKEN --outputDir "C:\DW1Tool-Releases"
```

**Option B: Upload to an existing release**

Create your release manually on GitHub first (with your description and tag), then:

```powershell
vpk upload github --repoUrl https://github.com/Ginoshie/DigimonWorldNet6 --tag 1.4.0 --token YOUR_GITHUB_TOKEN --merge --outputDir "C:\DW1Tool-Releases"
```

> Generate a personal access token at https://github.com/settings/tokens with `repo` scope.

## Notes

- Delta packages are generated automatically when previous `.nupkg` files exist in the releases output folder (`C:\DW1Tool-Releases`). Keep previous release files there for delta generation. This folder must stay **outside** `C:\DW1 Tool` (the pack dir), or previous packages get bundled into the new one and bloat it.
- The app checks for updates on startup via the GitHub Releases API. Users with an older version will see the update button automatically.
- First-time users download and run `DW1Tool-Setup.exe`. Existing users receive delta updates in-app.
