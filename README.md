# Blish-HUD-SigilRelicHUD

A Blish HUD module that shows the sigils and relic equipped on your active character next to the skill bar.

## Features

- Shows the sigils of both weapon sets, the aquatic weapons (when equipped) and the relic for the active character, grouped in a row next to the skill bar.
- Hovering an icon shows the item name and its effect.
- Positioned automatically next to the weapon skill bar and follows UI size, UI scale and resolution changes; adjustable X/Y offset.

## Usage

1. Build or install `SigilRelicHUD.bhm` into Blish HUD.
2. Make sure Blish HUD has an API key with the **characters** permission registered.
3. Enable **Sigil & Relic HUD** in the module list and approve the `characters` API permission.
4. Log in to a character; the equipped sigils and relic appear next to the skill bar.

## Building

Open `SigilRelicHUD/SigilRelicHUD.sln` in Visual Studio, or build with MSBuild:

```
msbuild SigilRelicHUD/SigilRelicHUD.sln /p:Configuration=Release /p:Platform=x64
```

NuGet packages are restored from `SigilRelicHUD/packages.config` into `SigilRelicHUD/packages/`. The build produces `SigilRelicHUD/bin/x64/Release/SigilRelicHUD.bhm`.

## Requirements

- Blish HUD 1.3.2 or newer.
