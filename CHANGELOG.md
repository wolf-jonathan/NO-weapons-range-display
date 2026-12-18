# Changelog

## 0.3.1

- Keep factory Reset defaults separate from migrated custom values.
- Separate Physical HUD and Vanilla Panel configuration sections, including independent statistics offsets, font scales, and range/arming toggles.
- Add AboveIcon and BelowInfo range placement choices for the physical HUD.
- Migrate saved shared settings into both displays while preserving existing independent settings on later launches.

## 0.3.0

- Add independent ShowVanillaPanel and ShowVanillaStats toggles so the corner panel and ranges work with NOTT Plus's MFD weapon list disabled.
- Support the physical weapon display introduced in Nuclear Option 0.35, with range and arming text centered above the weapon icon.
- Add optional symmetric top placement for weapon and countermeasure icons, with live height and spacing controls.
- Preserve native panel visibility and HUD/visor docking. Restore positions when disabled or unloaded.
- Cache range reads alongside arming information and display N/A for unavailable range limits.
- Extend assembly verification to cover physical HUD hooks and reflected fields.

## 0.2.10

- Fix OffsetY being clamped to zero when text fills the original statistics area. Vertical adjustment now uses the weapon box boundaries and accepts negative offsets.
- Omit ARM for unsupported or unavailable arming delays; hide an otherwise empty overlay and restore the weapon name.
- Add regression coverage for vertical positioning and optional arming text.

## 0.2.9

- Remove NEZ and its calculation hooks from the overlay.
- Expose live configuration-manager sliders for font scale, stats position, and weapon-name position, alongside existing display toggles.

## 0.2.8

- Keep MAX fixed to the selected weapon's configured nominal targeting limit.
- Remove calculated MAX and live/nominal markers. MIN also reads the current weapon definition; NEZ remains dynamic.

## 0.2.7 — initial public preview candidate

- Display MIN, MAX, NEZ, and ARM on one centered line with a uniform font size.
- Read live missile ranges from the game's calculation and nominal limits from weapon definitions.
- Resolve configured arming delays from supported weapon prefabs.
- Position the weapon name above the icon while preserving original panel sizes.

Known limitations are listed in the README. In-game release validation is still required.
