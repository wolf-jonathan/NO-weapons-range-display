# Scope

Keep this Nuclear Option mod focused on the flight HUD: selected weapon range and arming delay. Buying-menu changes require an explicit scope change. Preserve weapon behavior and network state.

# Workflow

1. Before changing displayed statistics, read [README.md](README.md#what-the-numbers-mean). Verify each new data source and its meaning against the installed game assemblies; use `N/A` when the value cannot be established.
2. Before changing Harmony targets or reflected members, inspect the installed assembly to confirm names, types, and relevant control flow. Resolve the game location from [the project](src/WeaponRangeHud.csproj) or the supplied `GamePath` override.
3. After code or build changes, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1` from the repo root. Resolve build failures before reporting completion.
4. For HUD behavior changes or release validation, read [docs/TESTING.md](docs/TESTING.md) and run the applicable in-game checks. Report build results separately from observed runtime results; list checks still pending.

# Implementation

- Keep Unity UI creation, updates, and cleanup on the game thread. Reuse overlay objects; cache weapon statistics outside the per-frame path.
- Follow the original HUD's visibility and styling. Clean up added objects and Harmony patches across disable, destruction, and plugin unload.
- Contain overlay failures: hide the affected display and log enough context once to diagnose the error.
- Reference installed game assemblies with `Copy Local` disabled. Keep proprietary game binaries outside Git and release artifacts.

# Installation

For deployment, configuration, or uninstall work, read [README.md](README.md#start-here). Use the existing PowerShell scripts; close the game before replacing the plugin DLL. Keep installation changes confined to this mod's plugin and configuration files.
