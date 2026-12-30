# Changelog

All notable changes to Sigil & Relic HUD are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Missing-sigil indicator: empty weapon sigil slots (such as a two-handed weapon with only one sigil or an off-hand without a sigil) are shown as dim placeholder slots with a tooltip. Can be toggled with the "Show missing sigils" setting.

### Changed

- Default overlay settings: Small icon size, horizontal offset 73 and vertical offset 175.

### Fixed

- Tooltips are now shown and hidden by the overlay itself instead of Blish HUD's automatic control tooltip, so disabling "Show tooltips" or leaving an icon no longer leaves the last tooltip visible on other icons.

## [1.0.0] - 2026-12-21

### Added

- Shows the sigils of both weapon sets, aquatic weapon sigils and the relic of the active character next to the skill bar.
- In-game-style tooltips with the item name in its rarity color, the weapon set and sigil slot (or relic) and the effect text.
- Support for legendary sigils and the Legendary Relic: the overlay shows the icon of the selected sigil or relic instead of the generic legendary icon.
- Visibility toggles for the overlay, relic, weapon set 2, aquatic sigils and tooltips.
- Icon size presets (Small 32 px, Medium 48 px, Large 64 px) and left/center/right alignment.
- Horizontal and vertical offsets limited to the game window, with a reset button.
- Automatic equipment refresh on character change and every 30 seconds, with a per-language item cache.
- English, German, French and Spanish localization.
