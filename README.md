# Blish-HUD-SigilRelicHUD

A Blish HUD module that shows the sigils and relic equipped on your active character next to the skill bar, so you notice when a fight-specific sigil is still equipped.

## In-game demo

![Sigil & Relic HUD overlay in game next to the skill bar](assets/sigil-relic-hud-demo.png)

## Features

- **Equipped sigils and relic next to the skill bar**: shows the sigils of weapon set 1 and weapon set 2, the sigils of both aquatic weapon sets (when any are equipped) and the relic, grouped in a single icon row. Empty slots and groups are hidden.
- **Hover tooltips**: hovering an icon shows an in-game-style tooltip with the item name in its rarity color (junk, basic, fine, masterwork, rare, exotic, ascended or legendary) and one font size larger than the rest of the tooltip, the weapon set and sigil slot (or relic) and the effect text from the API.
- **Anchored positioning**: offset 0 horizontally is the horizontal center of the screen and offset 0 vertically is the bottom of the screen. The icon row can be aligned left, center or right relative to the horizontal anchor (default: left). Default offsets are horizontal 73 and vertical 175 (175 px above the bottom of the screen). Positions are in Blish HUD UI units, so they follow UI size, UI scale and resolution changes. Offsets are limited to the current game window, so the overlay can only be moved within the visible game area. **Reset Offset** returns the offsets to their defaults (horizontal 73, vertical 175).
- **Icon size**: a dropdown selects the icon size: Small (32 px, default), Medium (48 px) or Large (64 px). Icon spacing and group gaps scale with the size.
- **Spacing**: sigils of the same set sit close together; weapon set 1 and 2 are separated by a smaller set gap (6 px at Small, scaling with icon size), and both aquatic sets use the same gap. Wider group gaps separate the land sets, the aquatic sets and the relic.
- **Missing-sigil indicator**: empty weapon sigil slots (for example a two-handed weapon with only one sigil, or an off-hand without a sigil) are shown as dim placeholder slots with a plus sign. Hovering one tells you which slot is empty. Can be turned off with **Show missing sigils** in the module settings.
- **Weapon set numbers**: all weapon set sigil icons (weapon sets 1 and 2 and both aquatic sets) carry a small `1` or `2` in the bottom-right corner, so the sets can be told apart at a glance.
- **Underwater marker**: aquatic sigil icons (including empty aquatic sigil placeholders) carry a small water-drop badge in the bottom-right corner, layered above the icon and below the set number with part of the drop sticking out to the left of the number, so they can be told apart from the land weapon sigils at a glance.
- **Visibility settings**: toggle the whole overlay, the relic, weapon set 2, aquatic sigils, missing-sigil placeholders and tooltips independently.
- **Automatic refresh**: equipment is loaded for the active character (from Mumble), refreshed immediately on character changes and polled every 30 seconds while in game. Item names, icons and effects are cached per language so only new item IDs are requested.
- Localized for English, German, French and Spanish, following Blish HUD's configured language.

## How it works

- Uses Blish HUD's `Gw2ApiManager` subtoken with the `characters` and `inventories` API permissions (the GW2 API requires one of `builds`/`inventories` in addition to `characters` for the equipment endpoint) to call `/v2/characters/:id/equipment` and reads the active equipment tab (legendary armory entries from inactive tabs are ignored).
- Weapon sigils come from the `upgrades` array of the weapon slots (`WeaponA1`/`WeaponA2`, `WeaponB1`/`WeaponB2`, and the two separate aquatic sets `WeaponAquaticA` and `WeaponAquaticB`); the relic comes from the `Relic` slot.
- Item names, icons and effect texts are resolved from `/v2/items`. Sigil effects are read from the upgrade component's infix upgrade buff description, relic effects from the item description.
- Legendary sigil and relic variants all share the same generic legendary icon in the API. A bundled map (`LegendaryItemMap.json`, 169 legendary variants: 81 sigils and 88 relics) points each variant to its exotic counterpart so the overlay shows the actual icon of the selected sigil or relic; the name and effect come from the legendary variant item.
- Icons are loaded through Blish HUD's render service texture cache.
- Aquatic sigil icons and empty aquatic sigil placeholders are drawn with a small water-drop marker (`SigilRelicHUD\ref\underwater.png`) in the bottom-right corner, layered above the sigil icon and below the set number; the drop is anchored to the number's left edge so the same part of it sticks out beside both the `1` and the `2`.
- Weapon set markers (`1`/`2`) are drawn with Blish HUD's Menomonia font in the bottom-right corner for the land sets and both aquatic sets; all marker sizes scale with the icon size, and empty sigil placeholders get the marker of their group as well.
- The overlay hides while no character is logged in or the map is open.

## Usage

1. Build or install `SigilRelicHUD.bhm` into Blish HUD.
2. Make sure Blish HUD has an API key with the **characters** and **inventories** permissions registered.
3. Enable **Sigil & Relic HUD** in the module list and approve the `characters` and `inventories` API permissions.
4. Log in to a character; the equipped sigils and relic appear at the default position (left aligned, horizontal offset 73, vertical offset 175). Visibility, tooltips, icon size, alignment and the X/Y offset can be changed in the module settings.

## Build

```powershell
dotnet build SigilRelicHUD\SigilRelicHUD.csproj -c Release
```

The packaged module is written to `SigilRelicHUD\bin\x64\Release\SigilRelicHUD.bhm`. The SDK-style `net472` project in `SigilRelicHUD\` references Blish HUD `1.3.2` for compilation only; Blish HUD supplies its dependencies at runtime, so they are not packaged in the `.bhm`. `SigilRelicHUD\build\SigilRelicHUD.targets` packages the build output, `manifest.json` and `ref\` into the module archive.

## Debugging

`SigilRelicHUD\Properties\launchSettings.json` provides two Visual Studio debug profiles that launch Blish HUD from `C:\Projects\Blish.HUD\Blish HUD.exe`:

- **Run with Blish HUD** – overlays Guild Wars 2 with the freshly built debug module.
- **Run with Powershell HUD** – overlays a PowerShell console instead of the game:

  ```text
  --debug --module "$(ProjectDir)$(OutputPath)$(TargetName).bhm" -p powershell -w ConsoleWindowClass
  ```

Select the profile from Visual Studio's debug target dropdown and press **F5**. The module path is generated from `$(ProjectDir)$(OutputPath)$(TargetName).bhm`, so it follows the active build configuration automatically. Update `executablePath` in `SigilRelicHUD\Properties\launchSettings.json` if your local Blish HUD executable lives elsewhere.

## Requirements

- Blish HUD 1.3.2 or newer.
- A Guild Wars 2 API key with the `characters` and `inventories` permissions registered in Blish HUD.
