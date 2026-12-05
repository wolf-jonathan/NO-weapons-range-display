# Publishing

## Before the first public release

1. Confirm the MIT license in `LICENSE` is included with release documentation.
2. Complete [in-game verification](TESTING.md), recording the actual game version. Keep the first release marked as a prerelease while the weapon-name clipping issue remains.
3. Review tracked files and commit author metadata for information intended to be public. Personal machine details have been removed from the guides; Git author identities are separate metadata.
4. Check GitHub CLI access with `gh auth status`. If authentication is needed, run `gh auth login -h github.com`.
5. Create an empty public GitHub repository. Do not initialize it with a README, license, or gitignore when pushing this existing history.
6. Commit the prepared publication files, configure `origin` with the new repository URL, and push the existing branch. Use the actual default branch name rather than assuming `main`.

The public release identity and target game version are configured in `release.json`. The NOMNOM generator accepts parameter overrides.

## Build release assets locally

From the repository root on Windows:

```powershell
.\scripts\package.ps1
```

Pass `-GamePath` for a nondefault game installation. This builds against a licensed local game, verifies the HUD hooks, runs layout regression checks, and produces these files under `artifacts/<version>/`:

- `WeaponRangeHud.dll`: fixed asset name for NOMNOM discovery.
- `WeaponRangeHud-<version>.zip`: manual-install package containing the plugin under `BepInEx/plugins/WeaponRangeHud`, plus project documentation and the license if present.
- `SHA256SUMS.txt`: hashes for the two assets.

Only upload those release assets. Do not upload the staging folder, game DLLs, BepInEx DLLs, local config, logs, or debug symbols. Hosted source checks intentionally test layout math only; the complete plugin requires local game assemblies.

The assembly version and BepInEx plugin version must match the project version before releasing. Keep the tag numeric with a `v` prefix, such as `v0.2.7`; use GitHub's prerelease flag rather than adding a suffix to the tag.

## Publish on GitHub

Create a draft release for the tested commit, using the version tag and `CHANGELOG.md` as a starting point for notes. Upload the DLL, manual ZIP, and checksum file. Include the tested game/BepInEx versions and known clipping issue in the notes. Inspect the draft, then publish as a prerelease.

Publish the source commit used for the DLL. Rebuild the package if source or bundled documentation changes after packaging, and use the resulting updated checksums. Do not replace already-published version assets with a different build; issue a new version.

## Register with NOMNOM for NOMM

NOMM sources its catalog from [NOMNOM](https://github.com/KopterBuzz/NOMNOM). Read the current [acceptance policy](https://github.com/KopterBuzz/NOMNOM#mod-submission-acceptance-policy) and [manifest schema/submission instructions](https://github.com/KopterBuzz/NOMNOM/blob/main/Docs/SCHEMA.md) before submitting.

After completing the game checks, generate the configured manifest:

```powershell
.\scripts\new-nomm-manifest.ps1
```

The script writes `artifacts/<version>/WeaponRangeHud.json` using `release.json`, the packaged DLL hash, numeric version, explicit DLL asset selector, and `isAiAssisted: "True"`. It initially marks the artifact as `pre-release`. A target game version in metadata does not replace in-game release validation.

1. Publish the GitHub prerelease and confirm its DLL URL resolves.
2. Validate the generated manifest against NOMNOM's current `ValidationSchema.json`. The schema can change; the generator is preparation, not approval.
3. Fork NOMNOM, add the generated file as `modManifests/WeaponRangeHud.json`, and submit a pull request to `main`.
4. Describe the mod as client-side HUD presentation and disclose the known issues and substantial AI assistance.
5. Wait for NOMNOM's validation and maintainer review. Listing and automatic updates begin only after acceptance.

The registry expects public unobfuscated source for custom DLLs and requires substantial AI assistance to be declared. The explicit `releaseAssetName` ensures the DLL is selected instead of the manual ZIP or checksum file. Configuration Manager is optional and is not declared as a required dependency.
