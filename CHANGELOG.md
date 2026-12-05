# Changelog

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
