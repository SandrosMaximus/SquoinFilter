# Squoin Filter

Squoin Filter is a BepInEx 5 mod for the H3VR2 PC port [RETUBED](https://github.com/TimBuckrue/RETUBED).

Cut down on coin clutter by choosing which low-value Squoins can appear in generated facility loot and enemy Sosig equipment.

Built for RETUBED 0.3.4 with H3VR2 v200609 and BepInEx 5.4.23.6.

## Install

1. Download `SquoinFilter.dll` from the release assets or [build it from source](#build-from-source).
2. Close the game. In the RETUBED launcher's **Mods** tab, enable **Mods on**, choose **Install from PC**, and select the DLL.
3. Launch the game with the mod enabled.

For manual installation, place the DLL in `recompdata/mods/BepInEx/plugins/SquoinFilter/` inside your RETUBED folder while the game is closed. When upgrading manually, replace the previous DLL.

To disable the mod, clear its checkbox in the **Mods** tab and restart the game. To remove it, select **Uninstall** in the launcher with the game closed.

## Settings

Before starting a facility run, open **RETUBED → Squoin Filter** on your wrist. Use **Allow 1**, **Allow 5**, **Allow 10**, **Allow 20**, and **Allow 50** to choose which coins can appear. By default, only 1-Squoin coins are filtered and **Compensate** is off. Settings are saved and take effect on your next run. Coins worth 100 or more are always allowed.

After the first launch, you can also edit `recompdata/mods/BepInEx/config/io.github.sandrosmaximus.squoinfilter.cfg` with the game closed. Set `DisabledDenominations` to a comma-separated list such as `1, 5, 10`, or leave it blank to allow every coin. Set `Compensate` to `true` to enable replacements.

## How filtering works

The filter runs after the game rolls its loot, before it places items in rooms or puts equipment in enemy backpacks and pockets. Skipping a coin avoids spawning a box just for that coin. A box that's part of the room layout can still be empty if it receives no loot. Loot table odds, rewards, bank transactions, and manually spawned items follow their normal paths.

**Compensate** gives each filtered coin a chance to become the next higher allowed denomination. If 1s are filtered and 5s are allowed, each filtered 1 has a 20% chance to become a 5. If 5s are filtered too, a 1 has a 10% chance to become a 10, assuming 10s are allowed. This preserves coin value on average across many rolls. The total can vary from run to run.

## Build from source

Run this from the repository folder in PowerShell, using your own RETUBED path.

```powershell
.\Build.ps1 -RetubedDir 'C:\Games\RETUBED'
```

The script uses RETUBED's bundled compiler and writes `dist/SquoinFilter.dll`. For a numbered local build, pass `-Revision 1` to write the DLL under `dist/local-r1/`.

Run the coin rules tests from the repository folder in PowerShell 7.

```powershell
Add-Type -Path (Resolve-Path src/CoinRules.cs, tests/CoinRulesTests.cs).Path
[CoinRulesTests]::Run()
```

## Credits

This plugin was created with the help of GPT-6.2 Sol.
