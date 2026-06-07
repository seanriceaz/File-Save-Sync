# File Save Sync

A small Windows background helper that gives every desktop app **one shared "current
project folder."** When you work a single client project across multiple apps — Adobe
Photoshop, Illustrator, InDesign, and friends — each app normally remembers its *own*
last save/open location, so you re-navigate to the same folder over and over. File Save
Sync fixes that by remembering the folder once and pointing every app's Save/Open dialog
at it.

> **Initial location only — it never locks the folder.** The helper sets a Save/Open
> dialog's *starting* folder once, then gets out of the way. You stay completely free to
> browse anywhere else; if you save somewhere new, that folder simply becomes the next
> shared "current folder."

## Why this exists

There is no free or paid built-in solution for this:

- **Adobe** stores file-handling locations *per application*. Its old cross-app *Sync
  Settings* feature was discontinued and never synced save folders anyway.
- **Windows** stores last-used dialog folders *per executable* under
  `HKCU\…\Explorer\ComDlg32\LastVisitedPidlMRU` — never shared across apps.

The enabling fact: modern Adobe CC apps use the **native Windows common file dialog**
(`IFileDialog`, window class `#32770`) for *Save As* / *Open*. A UI-Automation–based
helper can redirect those dialogs with **zero plugins**.

## How it works

- **Watch** — subscribes to UI Automation window-open events and detects native file
  dialogs belonging to tracked apps.
- **Redirect (once)** — sets the dialog's initial folder to the shared current folder,
  then never touches it again.
- **Capture** — tracks the folder you actually confirm the save/open in and promotes it
  to the new shared current folder (auto-tracking).
- **Tray UI** — enable/pause, view & open the current folder, a recent-folders list,
  "track all apps" toggle, run-at-startup toggle, and quit.

State lives in `%APPDATA%\FileSaveSync\state.json`; settings in `config.json`.

## Install & run

1. Download the latest `FileSaveSync-vX.Y.Z-win-x64.zip` from the
   [Releases page](https://github.com/seanriceaz/file-save-sync/releases/latest).
2. Unzip it anywhere and run `FileSaveSync.exe`. The build is **self-contained** — no
   separate .NET install is required.
3. A tray icon appears. Save into a folder from one app; the next app's Save/Open dialog
   opens there automatically. Use **Run at startup** in the tray menu to launch it at login.

### Tracked apps (default)

`photoshop.exe`, `illustrator.exe`, `indesign.exe`, `afterfx.exe`, `premiere pro.exe`,
`acrobat.exe`. Flip on **Track all apps** in the tray menu to redirect every app's
native dialog.

### Scope

Native common file dialogs only. Custom Adobe dialogs (*Export As*, *Save for Web*) are
not native and are out of scope for this MVP (a future Adobe CEP/UXP plugin phase).

## Project layout

```
File-Save-Sync.sln
src/
  FileSaveSync.Core/   net8.0          platform-agnostic, unit-tested core
  FileSaveSync.App/    net8.0-windows  WinForms tray app + UI Automation (FlaUI)
tests/
  FileSaveSync.Core.Tests/             xUnit (runs anywhere)
.github/workflows/     CI + release-on-merge
```

## Building

Requires the **.NET 8 SDK**.

```bash
# Core library + tests build and run on any OS:
dotnet test tests/FileSaveSync.Core.Tests

# The full solution (incl. the WinForms tray app) builds on Windows:
dotnet build File-Save-Sync.sln -c Release
```

> The `FileSaveSync.App` project targets `net8.0-windows` (WinForms). Building it
> requires the Windows Desktop SDK, which ships with the **official Microsoft .NET SDK**
> on Windows. The slimmed-down Linux distro packages omit it, so CI builds the app on a
> `windows-latest` runner.

## Updates

On startup the app checks GitHub for a newer release. If one is found it shows the
release notes and offers to open the download page. The check is best-effort and never
blocks the app — if you're offline or rate-limited, it silently does nothing.

The current build's version comes from the assembly version (set at release time to match
the git tag). Comparison logic lives in `FileSaveSync.Core/UpdateCheck.cs` and is unit
tested.

## Releases

Releases are cut automatically: **merging a PR into `main` runs
`.github/workflows/release.yml`**, which bumps the patch version from the latest `vX.Y.Z`
tag, builds a self-contained single-file `win-x64` executable, and publishes a GitHub
Release (with auto-generated notes) carrying the zipped artifact.

Because the workflow triggers on PR merges, it does not fire for commits pushed straight
to `main`. To cut the **first** release (or any ad-hoc build), run the *Release* workflow
manually from the Actions tab via **workflow_dispatch** — leave the version blank to
auto-bump, or enter an explicit version such as `0.1.0`.

Download the latest build from the
[Releases page](https://github.com/seanriceaz/file-save-sync/releases/latest).
