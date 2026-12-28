# Descent 3 Savegame Editor

[Deutsch](LIESMICH.md)

Source code for two graphical offline editors for Descent 3 savegames.
Developed with help from ChatGPT (OpenAI).

**Version 1.2.1.** The manual for each edition lists the supported saves and the tests that have been run.

## What's new in 1.2.1

Both editors accept a [decimal point or comma](#decimal-input) for shields,
energy, afterburner time and weapon mod energy costs. Invalid entries turn
yellow until corrected.
**Deutsch (Schweiz)** uses Swiss spelling and a decimal point.

## Changes in 1.2.0

- **Save and mod management.** Open a save or inspect a backup with a double-click. Restore a missing slot, deactivate a mod or bring back an earlier version of `extra.gam`. Both editors recognize each other's backups.
- **Per-ship settings.** Choose a Laser replacement, sound, firing patterns and costs in one dialog. Try the Phoenix Microwave cycle or the Magnum's triple Fusion on another compatible ship.
- **Secondary salvos.** Choose paired shots or up to four missiles on the Magnum-AHT. Four-shot Homing, Frag and Napalm Rocket salvos remain experimental.
- **Save verification.** Both editors check each requested change and verify that unrelated bytes remain intact before writing the file.
- **Windows 10/11.** The redesigned window adapts to the available screen space. The managers can move selected files to the Recycle Bin. Windows 98 keeps the rename and restore options.

In the [Descent 3 1.6 test](https://github.com/ixylon88/Descent3_Trainer/issues/19),
the game loaded the mod from AppData. [`4f2bb09`](https://github.com/ixylon88/Descent3/commit/4f2bb095270b5b5280371fa6b671be965fe13f62)
is based on [`4dce5f3`](https://github.com/DescentDevelopers/Descent3/commit/4dce5f3235f6df5b09093333affdb5cbf9316d40) from `main`.
See [Weapon mod](#weapon-mod) for the folder used by earlier builds.

## Downloads

The released program ZIPs for Windows 98 and Windows 10/11 are available on
[GitHub Releases](https://github.com/ixylon88/Descent3_Trainer/releases). Extract the entire ZIP for the
appropriate edition. Keep the German translation in the `de` folder for Windows 10/11.

For testing before a merge, see [pull request downloads](#builds-on-github).

## Editions

| Folder | Target system and technology | Save format reference |
| --- | --- | --- |
| [`windows10`](windows10/README.md) | Windows 10/11, C#, .NET Framework 4.8, WPF | Descent 3 `main` at revision `76049bb32d0a391ab35aedcd0716073c1e64d72a`, with known player layouts of 496 and 536 bytes |
| [`windows98`](windows98/README.md) | Windows 98, native C and ANSI Win32, with no additional runtime packages | Descent 3 `d3-historical` at revision `84e25b0b411284bad57b34f50fd976f1a8a2367f`, with a 496-byte player layout |

The editor's target operating system and the layout of the save file are
independent. The editors preserve the original save format.

## Features

- Add or remove individual primary weapons, secondary weapons, and countermeasures. Set the active selection and ammo counts.
- Export an `extra.gam` that makes the Laser slot on each of the four ships fire one of the ten standard secondary projectiles using energy.
- Read normal ammo limits from your own game data or set the technical maximum of 65,535.
- Edit shields, energy, afterburner charge, lives, and score, including values above the in-game limits.
- Set god mode, cloaking, Rapid Fire, the afterburner cooler, the energy-to-shield converter, and quad lasers.
- View the items stored in a save. Edit counts for Force Wall, Go Wingnut, and the five standard countermeasures when the corresponding definitions are present in the save.
- Unlock the Pyro-GL, Phoenix, Magnum-AHT, and Black Pyro when they are defined in the save. Have the game choose the Black Pyro automatically at the briefing, including in the main campaign.
- Edit the Guide-Bot name, radio messages, and supplies when the saved script state is recognized.
- Reveal the entire saved map.
- Review proposed changes and create backups when overwriting a save.
- Switch between English and German in the language menu. Use **Help → About**
  to open the included license texts, attribution notices and repository.

The manuals for each edition cover requirements, limits, and instructions in
detail. The repository contains no proprietary game data or real saves.

### Decimal input

Energy, shields, afterburner time and weapon mod energy costs accept both
`0.01` and `0,01`. Use a single decimal separator and omit thousands separators.
The language menu controls the display. **Deutsch** uses a comma.
**Deutsch (Schweiz)** and **English** use a point.

The Swiss option also uses `ss` in place of `ß` and Swiss quotation marks
(«…») in editor text. File paths and saved names keep their original spelling.

Switching languages updates valid entries immediately and preserves unsaved
digits. An invalid entry such as `0,0.1` stays editable and turns yellow.
The warning names the field and clears when the entry is corrected.
Switching languages alone leaves the save unchanged.

### Mission names and the game folder

The save records the mission filename, such as `d3.mn3`, `merc.mn3` or a
custom mission. Both editors show that name without opening the archive.
Descent 3 uses the HOG2 format for both general data archives (`.hog`)
and mission packages (`.mn3`). The game folder for **Weapon mod** contains
`d3.hog`. A mission typically lives in its `missions` subfolder.
**Load ship limits…** can also read a mission archive if it contains ship definitions.

### Weapon mod

A secondary weapon selected directly as the active primary uses its usual ammo
and firing pattern. The **Weapon mod** tab changes the normal Laser through
`extra.gam` so it fires secondary projectiles using ship energy. Open this tab
from the link below the active primary dropdown.

Click **Open game folder…** and select the folder containing `d3.hog`. Select
the game version in the Windows 10/11 editor. The Win98 editor installs in the
game folder for the original release.

The editor displays the install path and automatically loads the installed
`extra.gam` or the one supplied in the game archives. **Open mod file…** lets
you edit another GAM file or archive. **Reset to default template** returns to
automatic file selection and reloads that file's settings.

The overview shows each ship's Laser replacement and names the selected
firing pattern. For several patterns it shows the count. Choose **Edit ship…** next to the ship you want to change.
The dialog groups the Laser replacement, primary weapons and secondary weapons.

In **Laser replacement**, choose a projectile to enable Quad fire and secondary
sound. The name beside the sound option comes from the selected projectile.
Choose **Keep current entry** to change firing patterns alone. You can still
edit the Laser if the template has no supported firing patterns.
**OK** updates the overview. **Cancel** discards all edits in the dialog.

Choose a pattern and enter its cost for that ship. **Triple Omega** starts at
0.3 energy. **Triple Napalm** gives the primary Napalm cannon three streams,
with a default ammo cost of 9 as on the Magnum-AHT. The Magnum keeps its
built-in pattern. Napalm Rockets have their own setting.

For the **Microwave Cannon**, each ship starts with its own pattern. Choose
a ship in the list to use its cycle, or **Original** to undo the change.

| Model | Microwave cycle | Energy per step |
|---|---|---:|
| Pyro-GL | One shot alternating between two points | 0.2 |
| Phoenix | One shot cycling through four points | 0.25 |
| Magnum-AHT | A pair followed by a single shot | 0.3 |
| Black Pyro | Two shots together at every step | 0.2 |

**Triple Fusion** adds the center point and starts at 6 energy. The Magnum-AHT
already has this pattern. **Twin Vauss** uses the Phoenix pair at 34 rounds
per salvo. **Plasma** follows the Black Pyro rhythm of six pairs with a
longer pause after the first pair. The **Super Laser** can alternate between
two pairs like the Magnum. With Quad it fires all four points together.
These options are independent. Costs apply per firing step. The game also
handles the energy consumed while charging Fusion.

The **Magnum-AHT** has a separate selector for Concussion, Homing, Frag
and Napalm Rocket. **1 × (default)** keeps or restores the original single
shots. **2 ×** costs two rounds by default. With Concussion, the Magnum
alternates between two pairs of launch points. **4 ×** uses all four
points and starts at four rounds.

Only Concussion uses all four points in the original firing sequence.
For Homing, Frag and Napalm Rocket, **4 × (experimental)** assigns the
projectile to two extra points. Check the launch positions in game.
The editor leaves unfamiliar projectile assignments untouched.

For firing patterns, zero means no cost. Ammo costs are whole numbers from
0 to 65535. A four-missile salvo set to 1 still fires
four missiles. The existing launch sound plays once per salvo.
Install or export the mod to save your selections.

The dialog marks built-in patterns and keeps them unchanged. For example, the
standard Black Pyro already fires three Omega beams and pairs Concussion and
Homing. It can still pair Frag and Napalm Rocket. Only compatible patterns
appear. To undo a salvo, reopen the mod with the original game data available,
clear the checkbox or select **1 × (default)**, then install or export again. If the original pattern cannot
be verified, the editor preserves the current one.

The Laser energy field below the overview sets a positive cost per salvo for
all ships with a Laser replacement. When a mod has different costs, leave the
field blank to keep them. The Laser slot uses the ship's normal firing pattern and changes
to its Quad Laser pattern when the upgrade is active. **Quad salvo without
upgrade** uses the Quad pattern for normal fire as well. Descent 3 doubles
the configured cost while the Quad Laser upgrade is active.

**Secondary sound** is selected by default for new mod settings. The launch
sound name for the chosen secondary weapon appears beside the checkbox.
Each normal or Quad salvo uses the selected secondary weapon's launch sound
once. The editor uses the template's Laser sound when the option is cleared or
the selected secondary has no launch sound.
When an imported mod's firing sound differs from the selected secondary
weapon's sound, the editor identifies the affected ships and offers to select
the matching sound. The status bar reports the difference and any selection.

- **DescentDevelopers Windows builds from commit `67244d9`** read the loose
  file from `%APPDATA%\Outrage Entertainment\Descent 3`, alongside the
  `savegame` folder.
  [Engine change](https://github.com/DescentDevelopers/Descent3/pull/628)
- **The original Windows game, DescentDevelopers 1.5.0 and earlier builds**
  use the game's working directory. The Windows 10/11 editor defaults to the
  game folder. Start the game from that folder.

Close Descent 3 and click **Install mod file**. When updating an existing
`extra.gam`, the editor keeps a dated backup beside it. You can use
**Export copy…** to save a copy to a folder of your choice. Restart the game
and select the normal **Laser** on the modified ship. Press `1` if
**Super Laser** is active. The mod applies across saves and level changes. Guided and Black
Shark use the primary firing controls here. Their steering or manual
detonation controls belong to their regular secondary slots.

Exit the game and choose **Uninstall mod file** to keep the installed
`extra.gam` as a backup. **Manage mods…** lets you switch back by restoring
one backup to the selected location. A mission with its own ship definition
can override the exported entry.

### Manage saves and mods

The header shows the save folder and game folder. On Windows 10/11 both
paths appear below the save details.
Hover over a shortened path to see it in full. **Manage…** under **Save games**
opens the current save folder or asks you to choose one.

Double-click a save or select it and choose **Open**. You can inspect a backup
the same way. The active slot stays intact. Use **Save copy…** for edits.

You can restore a slot even when only its backups remain. **Restore**
uses the selected backup as the active file and moves the previous version
to a fresh backup. Both editors recognize each other's backup names.

On Windows 10/11, **Move to Recycle Bin** applies to your selection.
**Clean up backups** moves all listed backups in the current view to the
Recycle Bin after confirmation. This includes deactivated files. The
Windows 98 manager only renames files to deactivate or restore them.

### Rapid Fire

In the **Effects** group on the player tab, **Rapid Fire** multiplies the base
delay between shots by `0.7`, the same value used by the
[Rapid Fire pickup](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/generic.cpp#L380).
Turning it off restores the normal multiplier of `1.0`. An existing pickup
timer can end the saved effect.

## Inventory, countermeasures, and ship permissions

The **Saved entries** list on the **Inventory / ships** tab displays the
player's inventory. The **Countermeasures** tab lets you edit counts and choose
the active countermeasure. A count of `0` removes an editable entry.
**Owned: game limit** fills Chaff, Bouncing Betty, Seeker Mine, and Proximity
Mine to 12 each, and Gunboy to 4. The names of the 20 standard weapons and
five countermeasures follow the
[Descent 3 string file](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/data/fullhog/D3.STR).
Editing counts preserves the original descriptions, icons, and flags of existing
entries. New entries receive a text name and an empty icon field.

Force Wall and Go Wingnut come from the general game scripts. Their availability
as player items and their effects depend on the game version and game data.
The player inventory also displays mission items and existing Guide-Bot entries.
Go Wingnut in the inventory and the Guide-Bot's own supply are separate.
A zero count is editable when the definition is present. A dash with an amber
note means the definition is missing or the entry cannot be identified
uniquely. The editor preserves locked entries when saving other changes.

The checkboxes add ship permissions to the save. The regular single-player
briefing offers the Pyro-GL, Phoenix, and Magnum-AHT. In Mercenary, a script at
the end of level 2 unlocks the Black Pyro and locks the Phoenix.

**Allow only the Black Pyro** clears the other ship checkboxes. At the next
suitable briefing, the game automatically selects the Black Pyro as the only
permitted ship. This worked in the **main campaign** when advancing from level 1
to level 2 in the game. The button is also available in Mercenary if the save
contains a ship definition for the Black Pyro. The game may also carry the ship
permissions over to the pilot profile as you progress.

### Save format and game rules

- Player data and both inventories in [`main`](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/gamesave.cpp#L962-L975) and [`d3-historical`](https://github.com/DescentDevelopers/Descent3/blob/84e25b0b411284bad57b34f50fd976f1a8a2367f/Descent3/gamesave.cpp#L1014-L1030).
- [Pickup definitions and quantity limits](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/multisafe.cpp#L2800-L2981).
- [Ship names allowed in the briefing](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/ship.cpp#L124-L129), [automatic selection](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/TelCom.cpp#L3425-L3456), and the [Mercenary script](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/Merc02.cpp#L5095-L5104).

## Guide-Bot

The **Guide-Bot** tab edits the robot's name in the saved level, regular radio
messages, and supplies of Fire Extinguisher, Go Wingnut, Remote Control,
Guardian, and Antivirus. The name can contain up to seven ANSI characters, and
each supply can have a count from 0 to 127. The **Max** button next to a
supply sets its count to 127. **Select all** gives each empty supply one charge
and keeps existing counts. **Clear all** empties all five supplies.
**Owned: 127** fills supplies with a positive count to 127.
The tab displays the saved shield value.
The fields are available when the editor can identify the player's
Guide-Bot object and its OSIRIS script block and recognizes the saved layout.
When a definition or supported script section is missing, the link to the
player cannot be verified, or several records match, the tab explains why
editing is locked. This can happen in a valid save. The editor leaves the
script data untouched. The tests use synthetic saves for both ABI variants.

- [Guide-Bot script state](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/scripts/AIGame.cpp#L1476-L1536) and [serialization of OSIRIS script blocks](https://github.com/DescentDevelopers/Descent3/blob/de4bebf5f2d2523261956d0f28603e426eb88c63/Descent3/OsirisLoadandBind.cpp#L2993-L3015).

## Builds on GitHub

For pull requests targeting `dev` or `master`, each workflow offers its tested
editor ZIP after its checks pass. Sign in to GitHub, open **Actions**, select
the editor and the run for the PR, then use the download link in **Summary**
or the ZIP under **Artifacts**. Extract it once. The filename includes the PR
number, tested commit and run attempt. The summary also shows the SHA-256
digest and retention period in days.

PR downloads follow the [repository retention period](#ci-retention-and-historical-releases).
Screenshots and test saves stay on the runners. Pushes to `dev` and manual
test runs perform the same checks without offering downloads.

| Workflow | Checks |
| --- | --- |
| Windows 98 | Two MinGW-w64 builds on Ubuntu, ASan/UBSan data tests, PE and import checks, then a Windows smoke test of the exact ZIP |
| Windows 10 and 11 | Two WPF builds per host on Linux and Windows, byte comparison across hosts, Mono data tests and Windows UI tests |

The Win98 build sends its ZIP and two synthetic saves to the Windows job as
a compressed, masked job output. Windows validates the SHA-256 digest before
extraction. Both UI tests check the images for the offline gallery locally.

### Prepare a release draft

1. Set the same new version in [version.h](windows98/src/version.h) and the
   [GUI project](windows10/D3SaveEditor.Gui/D3SaveEditor.Gui.csproj). Merge
   through `dev` into `master`, including the workflows. Leave the tag uncreated.
2. Open **Actions → [Release](https://github.com/ixylon88/Descent3_Trainer/actions/workflows/release.yml) → Run workflow**.
   Select **master** and enter the expected tag in the form `vX.Y.Z`.
3. Open the draft linked in the successful run summary. Add the changes for
   this version, review the offline gallery and check the commit and all four
   files. The final **Publish release** step is manual. Check the repository's
   [immutable release setting](https://docs.github.com/en/code-security/concepts/supply-chain-security/immutable-releases)
   before publication.

[Release](.github/workflows/release.yml) pins the dispatch commit, calls both
test workflows and checks the versions, embedded revisions and ZIP hashes.
A changed `master` or an existing tag, draft or release stops the process.
Only this run stages temporary files for transfer. Cleanup removes them at
the end of the run with a one-day expiry as a fallback. After a failure,
inspect any incomplete draft before starting a new run with all jobs.
Existing drafts and assets are never overwritten.

The draft contains the unchanged ZIPs with versioned filenames, a standalone
HTML gallery with 14 pairs of synthetic screenshots and `SHA256SUMS.txt`
covering all three downloads. After downloading all four files, run
`sha256sum --check SHA256SUMS.txt` in that directory. The notes record the
source commit, tool versions and rebuild instructions. Each ZIP also includes
`SOURCE.txt`, a manifest of its other files and license notices. The Win98
package includes the [English](windows98/QUICKSTART.TXT) and [German](windows98/LIESMICH.TXT)
quick-start guides.

### Reproducible editor packages

From a Git checkout of the build commit, run the command for the target
edition. Both commands require Git and Python 3.10 or later. Each builds
`HEAD` twice at different paths, ignoring uncommitted changes and optional
artwork. The first checkout also runs the tests with `--test`.

**Windows 10/11** uses [SDK 10.0.405](build/global.json) and .NET Framework
4.8. The SDK pin applies inside the temporary checkouts so the original
solution can still use the SDK provided by Visual Studio. The three
`packages.lock.json` files pin the reference assemblies, MSTest and transitive
dependencies. Release builds use locked restore, deterministic compilation
and the SDK's source path mapping.

```powershell
python build/reproduce.py win10 --test
```

**Windows 98** uses Ubuntu 24.04 x86-64 with PowerShell 7 (`pwsh`) and the
[pinned MinGW-w64 packages](build/mingw-packages.txt). The script checks
[tool, header and library hashes](build/mingw.sha256). The linker writes a
zero timestamp. The PE audit checks the header and resource directories.

```bash
sudo apt-get update
sudo apt-get install -y --no-install-recommends g++ python3 $(cat build/mingw-packages.txt)
python3 build/reproduce.py win98 --test
```

[The comparison](build/reproduce.py) checks generated resources, the file
list, every file's SHA-256 and the full ZIP. [The writer](build/package_editor.py)
sorts paths, uses forward slashes, fixes timestamps to 1980-01-01 and stores
files uncompressed with mode `0644`. A mismatch fails the command before
export. A pass writes the ZIP, a `.zip.sha256` file and a separate build
report under `out/<commit>/`.

To cross-build the WPF package on Linux, install the same SDK and PowerShell 7
and run `python3 build/reproduce.py win10`. With `--test` the Linux build also
needs the Mono and C++ tools from the [workflow](.github/workflows/windows10.yml).
CI compares all four WPF ZIPs from Linux and Windows. The UI
tests run on Windows. The package build omits debug symbols because the
host-dependent PDB checksums also change the EXE and DLL. Ordinary builds
retain their symbols. The packaged configuration file uses CRLF.

Compare the same commit and pinned inputs. Even a squash merge with the
same source tree changes the embedded commit and the package digest.

### CI retention and historical releases

New workflow runs, checks, commit statuses, logs and PR downloads use the
retention period set in [Settings → Actions → General](https://github.com/ixylon88/Descent3_Trainer/settings/actions).
Changing the [retention period](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#configuring-the-retention-period-for-checks-workflow-runs-commit-statuses-artifacts-and-logs-in-your-repository)
leaves existing expiry dates unchanged. GitHub removes expired data
automatically, so routine CI needs no cleanup script.

For v1.0.0 through v1.2.0, the [release notes](https://github.com/ixylon88/Descent3_Trainer/releases)
link to the exact build commit and list the SHA-256 digest of each attached
file. To verify the [v1.2.0](https://github.com/ixylon88/Descent3_Trainer/releases/tag/v1.2.0)
Win98 ZIP without CI, run this command in the download directory and compare
the result with the line for the same filename in the release notes.

```powershell
(Get-FileHash -Algorithm SHA256 .\Descent3_Trainer-Win98-v1.2.0.zip).Hash.ToLowerInvariant()
```

These releases predate the reproducible build process. For v1.0.0 and
v1.1.0, the commit in `SOURCE.txt` differs from the tagged commit.
Both commits for each version have the same source tree.

## Build and test

The scripts are in the repository root. GitHub Actions uses the same scripts.

[`ShipLimits.cs`](windows10/D3SaveEditor.Core/ShipLimits.cs) is the GAM and
HOG2 reader in the Windows 10/11 editor. The Windows 98 reader uses
[`d3core.c`](windows98/src/d3core.c) for GAM pages and
[`d3files.c`](windows98/src/d3files.c) for HOG2 archives.

| Target | Environment | Build | Test |
| --- | --- | --- | --- |
| Windows 10/11 | Windows with the .NET SDK and .NET Framework 4.8 targeting pack | `build-windows10.cmd` | `test-windows10.cmd` |
| Windows 10/11 | Linux with C++17 and Mono development tools | | `sh test-windows10.sh` for the data tests |
| Windows 98 | Linux with i686 MinGW-w64, GCC/G++, and Python 3 | `sh build-windows98.sh` | `sh test-windows98.sh` after building |
| Windows 98 | Windows with i686 MinGW-w64 | `build-windows98.cmd` | |

Open [`windows10/D3SaveEditor.sln`](windows10/D3SaveEditor.sln) in Visual Studio.
Press **F5** to start `D3SaveEditor.Gui`. In **Test Explorer**, **Run All Tests**
runs the data tests and the WPF UI test from `D3SaveEditor.Tests`.

The Windows 98 tests run on the Linux development machine with ASan/UBSan and
check the imports of the built `windows98/D3EDIT98.EXE`. Copy the resulting EXE
to the Windows 98 computer. See
[`windows10/TESTS.md`](windows10/TESTS.md) and [`windows98/TESTS.md`](windows98/TESTS.md).

[NOTICE.md](NOTICE.md) and the documents in [docs/origin](docs/origin) record
the provenance of the initial source packages.

## License and provenance

The editor is licensed under **GPL-3.0-or-later**. See [`LICENSE`](LICENSE).
The original SPDX and copyright notices are included. The save format reference
and reused C++ declarations come from Descent 3, Copyright (C) 2024 Parallax
Software, from [DescentDevelopers/Descent3](https://github.com/DescentDevelopers/Descent3).

Both downloads include the historical Descent 3 MIT license text alongside
the editor's GPL. The Windows 98 download also includes its GCC Runtime
Library Exception in `COPYING.RUNTIME`. The complete list of license texts,
source revisions and credits is in [`NOTICE.md`](NOTICE.md).

When publishing on GitHub, include the license texts and existing copyright and
provenance notices. If you publish EXE files, also make the complete corresponding
source code and build scripts available. The applicable licenses govern
permission to publish. Third-party rights still apply to OpenAI output.

## Credits

Project idea and requirements by ixylon88. The editors and their documentation
were developed in collaboration with ChatGPT/Codex (OpenAI). This credits the
AI tool's contribution without claiming copyright for ChatGPT/Codex or review
or approval by OpenAI. The existing provenance notices credit the contributions
from Descent 3.

An independent community project. The original technical project status
is preserved in [`docs/origin/PROJEKTSTAND-Descent3.md`](docs/origin/PROJEKTSTAND-Descent3.md).
