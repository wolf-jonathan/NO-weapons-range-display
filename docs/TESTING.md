# In-game verification

Build and assembly checks do not establish correct Unity rendering or serialized weapon values.

## Build checks

1. Run `.\scripts\build.ps1`.
2. Run `.\scripts\verify-hud-hook.ps1` against the intended game installation.
3. Confirm both commands pass before installing.

## HUD and lifecycle

1. Start an offline flight. Check `BepInEx\LogOutput.log` for the plugin load, attachment, and label-population messages.
2. Confirm statistics are visible and centered inside the weapon border.
3. Switch weapons, fire the last round, rearm, switch aircraft, crash, respawn, and return to flight. Check for stale values or duplicate labels.
4. Toggle weapon visibility and the entire HUD. Statistics should follow the original weapon display.
5. Test supported resolutions, HUD scales, and cockpit/external views.
6. Toggle Enabled, ShowRange, and ShowArmDelay. Confirm visibility and formatting.
7. Test alongside other HUD mods and inspect logs for conflicts.
8. After offline checks, test joining and normal HUD behavior in a permitted multiplayer session.
9. Uninstall the plugin and confirm the additional display disappears.

## Range and arming data

1. Select a missile with ammunition but no target. Expect nominal MIN/MAX and NEZ N/A.
2. Select a known target. After the next range calculation, expect `(live)` beside NEZ. Compare values with the game's missile range ladder.
3. Change launch speed, altitude, and target conditions. Confirm MAX/NEZ follow subsequent game calculations.
4. Remove targets, exhaust ammunition, or switch stations, including stations using the same weapon. Old live values must give way to nominal values until a matching calculation exists.
5. Switch between single and multiple targets. Confirm the display follows the game's aggregate result.
6. Compare nominal values with weapon definitions. Record differences from buying-menu presentation rather than assuming those displays use the same range definition.
7. Check supported seeker types for configured arming delay; unsupported types should show N/A. The delay must not be presented as a countdown.
8. Check guns, bombs, and unsupported weapons for unavailable values rather than fabricated NEZ estimates.

## Panel layout

1. Confirm MIN/MAX, NEZ, and ARM DELAY remain inside the weapon border at the right screen edge.
2. Confirm weapon and countermeasure boxes extend equally and retain their top edges.
3. Confirm existing icons, names, and ammunition retain their positions.
4. Confirm the entire capacitor container, including its background, bar, and readout, moves below the expanded boxes with its original gap.
5. Hide statistics or disable the overlay. Confirm panel heights follow visible rows and original geometry returns when all statistics are hidden.
6. Change resolution and HUD scale, then switch aircraft or respawn. Check for accumulating height or displacement.
7. If the panel hierarchy cannot be resolved, confirm a single layout error is logged and the additional display hides.

## Issue reports

Include mod version, game build, weapon type, view, resolution, HUD scale, reproduction steps, and relevant log excerpts. Remove usernames, local user-directory paths, server details, and other personal information before posting logs.
