# Weapon Range HUD

A BepInEx 5 mod for Nuclear Option that displays weapon range and arming information in the flight HUD.

## Features

- Minimum range, maximum range, and no-escape zone (NEZ).
- Live missile range estimates from the game's own calculations.
- Nominal range limits when live calculations are unavailable.
- Configured arming delay for supported weapons.
- Weapon name centered above the icon, with compact statistics below it inside the original weapon box.

The mod changes local HUD presentation. Buying menus and weapon behavior are unchanged.

## Requirements

- Nuclear Option on Windows.
- BepInEx 5 installed in the game directory.
- .NET 8 SDK to build from source.
- .NET Framework 4.7.2 reference assemblies.

The project currently includes a fallback reference-assembly path for a cached targeting package. If that path is unavailable, provide `FrameworkPathOverride` as described below.

## Start here

Close the game, open PowerShell in the repository root, and run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

The script builds the plugin and copies its DLL into `BepInEx\plugins\WeaponRangeHud`. The default game directory is the standard Steam installation location. To override it:

```powershell
.\scripts\install.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\Nuclear Option'
```

Write permission to the destination plugin folder is required.

Launch through Steam and enter a flight. Check `BepInEx\LogOutput.log` for the plugin load message, `Attached weapon stats to WeaponStatus.`, and `Weapon stats label populated:`.

## What the numbers mean

| Readout | Meaning |
| --- | --- |
| MIN | Minimum targeting range from the current weapon definition or active missile HUD. |
| MAX | The game's calculated maximum missile range when available; otherwise the nominal targeting limit. |
| NEZ | The game's no-escape range estimate for current targeting conditions. |
| ARM | Configured arming delay after spawn for a supported seeker or guidance component. |
| -- / N/A | A value is unavailable or unsupported. |

All distances use kilometers; arming delay uses seconds.

The `L` indicator means MAX and NEZ come from a completed game calculation using missile statistics, launch speed, launch/target altitude, target distance, and target speed. Values follow the game's update cadence. With multiple targets, the display mirrors the game's aggregate HUD result.

The `N` indicator means MIN/MAX come from the weapon's targeting requirements. NEZ remains `--` until a matching live calculation exists. Nominal range can differ from practical flight distance or buying-menu presentation. A shared `km` suffix applies to all three range numbers.

Arming delay is not a countdown or a guarantee that the weapon is armed. The asterisk indicates that additional conditions, such as altitude or seeker logic, may apply.

Weapon values and ballistics formulas are read from the game rather than maintained in hardcoded tables. Stat changes appear in subsequent reads or calculations. Game API changes can still require a mod update.

## Configuration

After the first launch, locate the Weapon Range HUD configuration file in `BepInEx\config`. Its header identifies the plugin.

| Section | Setting | Purpose |
| --- | --- | --- |
| HUD | Enabled | Toggle the overlay. |
| HUD | ShowRange | Toggle MIN/MAX/NEZ. |
| HUD | ShowArmDelay | Toggle arming delay. |
| Layout | OffsetX | Horizontal adjustment from the weapon-panel center. |
| Layout | OffsetY | Upward adjustment inside the available statistics area. |

Both layout offsets default to zero. Close the game before editing the file, or use a compatible BepInEx configuration manager.

Weapon, countermeasure, and capacitor boxes retain their original sizes and positions. The weapon name mirrors above the icon's center with a small downward inset and returns when the overlay hides or unloads. Using the icon center avoids relying on transparent padding at the sprite's edges. Range statistics use the lower area beneath the icon, at most 95% of the weapon-name font size, and shrink to fit. MIN, MAX, NEZ, and ARM share one centered line and the same font size; the whole line shrinks together to fit. Offsets are clamped to keep the statistics within the box. Legacy offsets under `[HUD]` are unused.

## Build and validate

Build without installing:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

Output: `src\bin\Release\net472\WeaponRangeHud.dll`.

To specify reference assemblies explicitly:

```powershell
dotnet build .\src\WeaponRangeHud.csproj -c Release "-p:FrameworkPathOverride=C:\ReferenceAssemblies\v4.7.2"
```

Use an existing reference-assembly directory. The build references installed game assemblies with Copy Local disabled; game DLLs must remain outside release artifacts.

Run `.\scripts\verify-hud-hook.ps1` after building to verify the HUD hook and range-calculation contracts against the installed game. Follow [the in-game testing guide](docs/TESTING.md) to validate rendering and behavior.

Run `dotnet run --project tests\LayoutChecks` to check layout math with padded icons, alternate pivots, and panel-edge constraints. These synthetic checks do not replace in-game rendering checks.

## Compatibility and implementation

The plugin targets BepInEx 5 and .NET Framework 4.7.2. In-game placement, numerical behavior, multiplayer compatibility, and interactions with other HUD mods require testing; a successful build alone does not establish compatibility.

The HUD attaches through `WeaponStatus.SetCurrentStation`. Live ranges are observed after `HUDMissileState.CalcWeaponRange`; the plugin does not run a second ballistic simulation.

Supported arming-delay components include `ARHSeeker`, `SARHSeeker`, `OpticalSeeker`, `OpticalSeekerBomb`, and `BallisticMissileGuidance`. Unsupported arming schemes display N/A.

## Uninstall

Close the game and remove `BepInEx\plugins\WeaponRangeHud\WeaponRangeHud.dll`. Optionally remove the plugin's configuration file.
