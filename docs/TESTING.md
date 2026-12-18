# In-game verification

Build and assembly checks do not establish correct Unity rendering or serialized weapon values.

## Verification recorded for 0.3.1

- Build passed with zero warnings and errors. Installed DLL matches the built DLL.
- In-game placement, independent settings, and configuration migration are left for manual testing at the user's request.

## Verification recorded for 0.3.0

- Game 0.35, offline Free Flight Heartland, CI-22 Cricket, 2048×1152, 100% HUD text scale.
- Observed symmetric top panels, live PanelsAtTop restoration without drift, and range updates when switching between the 20mm cannon, IRM-S2, and AGR-18.
- With NOTT Plus's CM & Weapon Display feature disabled, observed the vanilla corner panel with ranges and no cockpit MFD weapon list. ShowVanillaPanel and ShowVanillaStats toggled independently live. Disabling the mod restored native corner-panel visibility. Restored all three toggles to enabled after validation.
- Build, installed-assembly hook verification, and LayoutChecks passed. Inspected all 89 current WeaponInfo definitions for range coverage.
- Other aircraft, HUD scales, visor docking, respawn/rearm, plugin unload, and multiplayer remain pending. The revised range placement above the physical HUD icon needs visual confirmation.

## Physical HUD (0.35)

1. Set the game's Weapons and countermeasures option to HMD. Enter an offline flight and verify a single MIN/MAX/ARM line centered above the selected weapon icon. Switch Physical HUD RangePlacement between AboveIcon and BelowInfo. With zero offsets, verify placement above the icon and below the native name/ammo respectively, including repeated switches and weapon changes.
2. With PanelsAtTop enabled, confirm the weapon icon is on the right and countermeasure icon on the left, equally spaced from HUD center and at equal heights.
3. Toggle PanelsAtTop repeatedly and change PanelHorizontal and PanelHeight live. Confirm stock placement restores exactly, with no drift or duplicate labels.
4. Turn HUD Enabled off and on. Check both stock positions and added text visibility restore correctly.
5. Change weapon and countermeasure selection, HUD scale, view, and aircraft. Look away from boresight and back to exercise HUD/visor docking.
6. Change the native Weapons and countermeasures option between HMD, Corner, and None. Range text must follow the active display and hide with it.
7. Check range values on guns, missiles, bombs, and newly available weapons. ATP-1 is configured for 1–8 km, AGR-24 Kingpin for 0.5–8 km, and PAB-80LR for 1–10 km in the inspected 0.35 assets. These are nominal targeting limits.
8. Exercise respawn, rearm, mission reload, and plugin unload. Inspect logs for overlay failures. Repeat multiplayer checks in a permitted session.
9. Disable NOTT Plus's CM & Weapon Display feature. With Vanilla Panel ShowPanel and ShowStats enabled, verify the corner panel shows ranges. Toggle each setting live. Disable this mod and verify native corner-panel visibility is restored.
10. Change Physical HUD offsets, font scale, range and arming toggles. Confirm the vanilla panel is unaffected. Repeat with Vanilla Panel settings and confirm the physical HUD is unaffected.
11. Upgrade from a config with non-default shared settings. Confirm values migrate into both sections. Save different values in each section, restart, and confirm independence and persistence. A fresh config must use standard defaults.

The panel-layout checks below describe the legacy canvas display. Physical HUD text keeps native name and ammo positions.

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
