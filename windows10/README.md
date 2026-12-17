# Descent 3 Savegame Editor · Windows 10 / 11

[Deutsch](LIESMICH.md)

**Version 1.2.0.** The editor uses WPF and .NET Framework 4.8. Editing saves requires neither network access nor administrator privileges. Saving requires write access to the destination folder.

## Getting started

1. Extract the entire Windows 10/11 ZIP from [GitHub Releases](https://github.com/ixylon88/Descent3_Trainer/releases) and run **D3SaveEditor.exe**. Keep `D3SaveEditor.Core.dll` and `D3SaveEditor.exe.config` in the same folder. The `de` subfolder contains the German translation. To run from source, see [Source code and building](#source-code-and-building).
2. Create a save in Descent 3 and exit the game.
3. Click **Open…** under **Save games**. Descent 3 typically names its save files `saveg000` through `saveg007`, without a file extension, in the `savegame` subfolder of the writable game directory. You can also drop a file into the window or pass it as a command-line argument.
4. Set the values and checkboxes you want. **File / changes → Check changes** shows the proposed changes.
5. **Save + backup** replaces the open save and creates a dated backup in the same folder. Reload the save in the game.

**Save copy…** writes a separate file with the suggested extension `.edited`. To make Descent 3 show the copy as a slot, place it in the correct save folder under a name such as `saveg001`. An existing destination file is backed up before it is overwritten. The editor leaves `.cnt` files alone.

**Help → About** links to the bundled license and attribution texts and to
the GitHub repository.

You can resize or maximize the editor. At startup it fits the work area of
the monitor where it opens, leaving room for the taskbar. If space is
limited, scroll within the selected tab. On very narrow screens a horizontal
scrollbar gives access to the full toolbar. On wide screens the folder paths
and change report expand while the **Max** buttons stay beside their values.

### Optional launcher animation

To show the orb in the status area, supply the nine original BMPs,
`Anim0.bmp` through `Anim8.bmp`, from the
[Descent 3 launcher](https://github.com/DescentDevelopers/Descent3/tree/de4bebf5f2d2523261956d0f28603e426eb88c63/legacy/D3Launch/res).
You can place them next to `D3SaveEditor.exe`. For local builds, put them in
`pics/` at the repository root and the build will copy them to the output folder.
Git ignores the launcher graphics and the release ZIP omits them. The build
embeds the separate application icon from `pics/Startrail-Win10-11.ico` in
`D3SaveEditor.exe`, even when the animation files are missing.

The editor loads all nine frames into memory on startup. When all frames are
present and readable, the orb advances to the next frame every 100 ms at its
original size of 64 × 64 pixels. The orb stays hidden if any frame is missing
or unreadable.

## Features

| Area | Options |
|---|---|
| Primary weapons | Add or remove all ten weapons individually, choose the active weapon, and edit ammo for Vauss, Mass Driver, and Napalm |
| Secondary weapons | Add or remove all ten weapons individually, choose the active weapon, and set ammo counts from 0 to 65,535 |
| Supplies | Set shields and energy or fill them to 200, and set the afterburner charge or refill it to 5 seconds |
| Effects | Toggle god mode, cloaking, and Rapid Fire. Extend god mode and cloaking |
| Equipment | Add or remove the afterburner cooler, energy-to-shield converter, and quad lasers |
| Countermeasures | Set counts and the active countermeasure, and refill owned countermeasures to the game limit |
| Inventory / ships | View the player's inventory, edit supported items, unlock ships, and enable the Black Pyro for a briefing |
| Guide-Bot | Edit the name, radio messages, and supplies when the editor can identify the script state |
| Map | Reveal the entire saved map. Leave the box unchecked to keep the saved exploration |
| Other values | Edit lives and score |
| Files | Review changes, save a copy, create automatic backups, and detect changes to the original file after opening |

Keep at least one primary weapon from the save. If you remove the active weapon,
the editor selects one you still have when needed. Clearing a weapon's checkbox
sets its displayed ammo count to zero. The editor preserves the flare and any
additional unknown ownership bits.

The link below the active primary opens the **Weapon mod** tab.
For **Game version**, choose the game folder for 1.4 and 1.5. The mod
worked in game with [1.5.0 at c01ef38](https://github.com/DescentDevelopers/Descent3/commit/c01ef38bbaebec9a0d392be4bc6aaec82d09acef).
Early 1.6 builds also use the game folder. Starting with
[67244d9](https://github.com/DescentDevelopers/Descent3/pull/628), select
**AppData**. The [1.6 in-game test](https://github.com/ixylon88/Descent3_Trainer/issues/19)
confirmed that the mod loads from AppData. [`4f2bb09`](https://github.com/ixylon88/Descent3/commit/4f2bb095270b5b5280371fa6b671be965fe13f62)
is based on [`4dce5f3`](https://github.com/DescentDevelopers/Descent3/commit/4dce5f3235f6df5b09093333affdb5cbf9316d40) from `main`.
To test a Laser replacement, load the ship you edited and select its normal
**Laser**. Press `1` if **Super Laser** is active.

On current builds, launch the game with `-logfile` and check `Welcome to Descent 3`
and `Local dir` in `Descent3.log` for the build and directory.

Choose **Edit ship…** to set the Laser replacement, Quad fire, secondary
sound and primary and secondary firing patterns in one dialog.
Select the original Microwave cycle or another ship's pattern. The Phoenix
cycles through four points. The Magnum alternates a pair and a single shot.
Compatible templates also offer Triple Fusion, Twin Vauss, the Black Pyro
Plasma rhythm and alternating Super Laser pairs.
**OK** updates the overview. **Cancel** discards the dialog changes.
On the Magnum-AHT, select single, paired or four-shot fire for Concussion,
Homing, Frag and Napalm Rocket. The last three four-shot options are
experimental. Set each pattern's cost separately. You can keep the current Laser entry.
[Install a GAM add-on](../README.md#weapon-mod) to fire secondary projectiles
from the normal Laser using ship energy.

See the [main guide](../README.md#inventory-countermeasures-and-ship-permissions)
for instructions on the **Inventory / ships** tab.

## Refill limits

**Max 200** sets shields and energy to their normal maximum. **Full (5 s)**
refills the afterburner to its normal capacity. **Max 1M** sets the corresponding
value to 999,999.

The save contains current ammo counts. Normal ship capacities come from the
proprietary game data. The editor provides two ways to refill ammo.

- **Owned: ship limit** uses the ship's normal capacities. Click **Load ship limits…** and open `Table.gam`, `d3.hog`, or the appropriate HOG2 mission archive from your installation. The editor matches the limits to the saved ship name. For mods, load the corresponding definitions. Later definitions override earlier ones with the same name.
- **Owned: 65,535** uses the maximum value of the unsigned 16-bit ammo counter. The game may reduce ammo to its normal limits when you switch ships.

Each **Max** button uses the loaded ship limit, or 65,535 when there is no
definition for the current ship. The editor shows which limit applies and refills
ammo only for weapons with their checkboxes selected.

## God mode and cloaking

Descent 3 saves a flag and the remaining time for each effect. When you turn
an effect on, the editor sets its duration to **1,000,000,000 seconds** in the
save file. Level changes, missions, scripts, or the game itself can end the effects.

Opening and saving a file without changing an existing timed power-up preserves
its remaining duration. Click **Extend** to renew an effect that is already
active. The editor changes cloaking in the effect block of the player object
and god mode in the player block. It sets quad lasers in the inventory and
in both laser weapon batteries.

## Manage save games and mods

Exit the game first. Save or reset pending edits before changing the open slot.

The folder pickers for saves and the game installation each have their own
Windows history. After a restart, confirm the suggested folder or browse to
another one. When a save is open, its folder takes priority in the manager.

**Load ship limits…** and **Open game folder…** share their last successful
location across restarts. Loading a mission from `missions` makes both
dialogs start there. The active installation, mod target and save folder
stay the same. If the folder disappears, both dialogs fall back to the
last confirmed game folder.

The header shows the save folder and the game folder containing `d3.hog`.
Hover over a shortened path to read it in full. Selecting AppData changes
the mod destination only.

- **Manage…** next to **Save + backup** lists `savegNNN` files and
  their backups. With no open save, pick a folder. You can also change folders
  in the manager. Companion `.cnt` files and `.edited` copies stay untouched.
- Double-click a save or backup, or select one row and click **Open** next to
  **Close**. The manager closes once the file loads. Cancelling a discard
  prompt or opening an invalid file leaves the current draft and list intact.
  Opening a backup leaves the active slot unchanged. Use **Save copy…** for
  edits or **Restore** to activate the backup.
- In **Weapon mod**, choose the game folder and installation location.
  **Manage mods…** lists that location's loose `extra.gam` and its backups.
  It leaves HOG archives and separately named exports alone. Changing the
  active mod reloads its settings, so export any draft you want to keep first.
- **Deactivate** or **Uninstall mod file** renames the active file to a backup.
  Uninstall requires a readable `extra.gam` with a supported ship at the
  selected destination. You can still use **Manage mods…** to recover a backup.
  Select one backup and choose **Restore** to activate it. Its original slot
  or mod name is fixed. The previous active file becomes a new backup.
  Both `saveg000.bak-20261024-203000-123-a1b2c3` and the Windows 98 format
  `saveg000.bak-20261024-210000-0` are recognized.
- **Move to Recycle Bin** works on the selection, including active files.
  Use Ctrl or Shift for multiple rows. **Clean up backups** ignores the
  selection and moves **all** backups shown in this folder, including the
  last remaining copy of a deactivated slot or mod. Active files stay in
  place during cleanup. Check the confirmation before proceeding.
  Recycling requires a local fixed drive and a working Windows Recycle Bin.
  If Windows declines a request, the editor stops and refreshes the list.
  Files already moved remain in the Recycle Bin.

## Compatibility and testing

The editor uses the [Descent 3 source code](https://github.com/DescentDevelopers/Descent3)
at commit `76049bb32d0a391ab35aedcd0716073c1e64d72a` from October 23, 2026.

It supports the documented little-endian save format versions **0, 1, and 2**,
and the known Windows player structures of **496 bytes (32-bit)** and
**536 bytes (64-bit)**. The editor writes each save using its original layout.
It rejects unsupported builds and structures it cannot reliably identify.

The editor has been tested with real saves by the project owner. The automated
data and WPF tests use synthetic files; they do not cover every mission, mod, or
game build. See [`TESTS.md`](TESTS.md).

The source code describes the save format. A playable save also needs a
complete level state, including its mission, objects, and scripts. Start with
a file previously saved in the game.

## Source code and building

Open [`D3SaveEditor.sln`](D3SaveEditor.sln) in Visual Studio 2022 or newer and
press **F5** to start **D3SaveEditor.Gui**. Use the Visual Studio Installer to
install the **.NET desktop development** workload and the
**.NET Framework 4.8 targeting pack**.

| Project | Responsibilities |
| --- | --- |
| `D3SaveEditor.Gui` | WPF window in `MainView.xaml`, UI logic in `MainView.xaml.cs`, dialogs, and application startup |
| `D3SaveEditor.Core` | Save format, edits, file access, and backups. [`ShipLimits.cs`](D3SaveEditor.Core/ShipLimits.cs) reads GAM tables and HOG2 archives. [`WeaponMod.cs`](D3SaveEditor.Core/WeaponMod.cs) uses that reader to export the modified ship pages. |
| `D3SaveEditor.Tests` | Data tests and the WPF UI test in Visual Studio Test Explorer |

The `Version` property in `D3SaveEditor.Gui/D3SaveEditor.Gui.csproj` sets both
the product version and the version shown by the language selector.

The WPF service `LocalizationService` reads UI text from `UiStrings.resx` and
`UiStrings.de.resx`. WPF updates bound text through `INotifyPropertyChanged`
when the language changes. `Messages.resx` and `Messages.de.resx` contain
validation messages, change summaries, and weapon and countermeasure names
for the editor. Descent 3 uses its own language files. English is the neutral
language. The editor starts in German if Windows uses German as its display
language.

From the repository root on Windows, `build-windows10.cmd` builds the editor
in the Release configuration with the .NET SDK. `test-windows10.cmd` builds
and runs the test project. The program files are in `D3SaveEditor.Gui/bin/Debug/net48`
or `D3SaveEditor.Gui/bin/Release/net48`. The test project uses MSTest from NuGet.

The editor is licensed under **GPL-3.0-or-later**. See [`LICENSE`](LICENSE).
The package contains no proprietary game content. The save format reference and
reused C++ declarations come from Descent 3, Copyright (C) 2024 Parallax Software.
This editor is an independent community project.
