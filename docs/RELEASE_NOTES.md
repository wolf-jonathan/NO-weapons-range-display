# Weapon Range HUD 0.2.7 — preview

Target game version: Nuclear Option 0.34.6. Requires BepInEx 5.

- Displays MIN, MAX, NEZ, and ARM in one centered HUD readout.
- Uses the game's range calculations and current weapon definitions.
- Keeps the original weapon, countermeasure, and capacitor panel sizes.
- MIT licensed; developed with substantial AI assistance.

## Known issues

- The weapon name can clip into or overlap the icon, depending on weapon artwork and HUD layout.
- MAX switches between nominal targeting limits (`N`) and calculated reach (`L`), which can produce a large jump. These values are not interchangeable engagement guarantees.
- Text can shrink to fit; unsupported arming schemes display N/A.
- Multiplayer and other HUD mod combinations need further testing.

## Install

With BepInEx 5 installed, close the game and copy `WeaponRangeHud.dll` into `BepInEx/plugins/WeaponRangeHud/`. Alternatively, extract the manual-install ZIP into the game directory.

The automated build, hook-contract, and layout checks pass. Full in-game release validation remains pending.
