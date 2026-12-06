# In-game verification

Build and assembly checks do not establish correct Unity rendering or serialized weapon values.

## Build checks

1. Run `.\scripts\build.ps1`.
2. Run `.\scripts\verify-hud-hook.ps1` against the intended game installation.
3. Confirm both commands pass before installing.
4. Run `dotnet run --project tests\LayoutChecks`. This regression check covers transparent icon padding that could move the name off-panel and collapse the statistics area.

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

1. Select a weapon and confirm MIN/MAX match its current definition. No NEZ or L/N marker should appear.
2. Select and remove targets; change speed and altitude. Confirm MIN/MAX remain fixed for that weapon.
3. Switch weapons and verify their configured limits and supported arming delays update.
4. Open Configuration Manager (default F1), expand Weapon Range HUD, and change all toggles and sliders. Verify font size, stats offsets, and name offset apply immediately without reopening the flight.
5. Disable all stats and confirm the name returns to its original position. Re-enable and check for drift.
6. Test without Configuration Manager installed: config-file settings must still work.
7. Unsupported arming schemes should omit ARM entirely, including its separator. With ranges disabled, the overlay should hide and the name should return to its original position. Verify known zero-second delays remain visible. ARM is a configured delay, not a live countdown.
8. Change OffsetY from 0 to +5 and +10 in Configuration Manager: verify immediate upward movement even when the original stats area is full. Negative values should move down until the box bottom is reached. Test both extreme values for containment, and restore 0 afterward.

## Panel layout

1. Confirm the single MIN/MAX/ARM row are centered inside the original weapon border at the right screen edge. Check long values and unavailable values for clipping.
2. Confirm weapon and countermeasure boxes retain their original sizes and positions.
3. Confirm icons and ammunition retain their positions. The weapon name should mirror above the icon center and remain within the panel edges. Statistics should occupy the original name area below the icon. Test multiple icon aspect ratios, transparent sprite margins, and long weapon names for overlap and containment.
4. Confirm the entire capacitor container retains its original size and position.
5. Hide statistics or disable the overlay. Confirm the weapon name returns to its original position; repeat toggles to check for drift.
6. Change resolution and HUD scale, then switch aircraft or respawn. Check all text fits without overlap, clipping, or accumulating displacement.
7. If the panel hierarchy cannot be resolved, confirm a single layout error is logged and the additional display hides.

## Issue reports

Include mod version, game build, weapon type, view, resolution, HUD scale, reproduction steps, and relevant log excerpts. Remove usernames, local user-directory paths, server details, and other personal information before posting logs.
