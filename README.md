# RarityRecolor

A code mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open reimplementation of Kenshi's engine. It does nothing in the original game.

Gives weapons, armour, crossbows and robotic limbs a coloured frame and a light tint by grade. No settings.

## Colours

- Weapons by maker: grey (Unknown), tan (Ancient), green (Catun), blue (Skeleton Smiths), orange (Edgewalkers), red (Meitou, shimmering border). Pips in the corner show the rank within the maker
- Armour, crossbows and robotic limbs by grade: grey (Prototype), tan (Shoddy), blue (Standard), green (High), yellow (Specialist), purple (Masterwork)
- Shown on item cells in the inventory, trader windows and machine grids, on a weapon's grade line in its tooltip and on the name label of an item on the ground

## Install

Subscribe on the Steam Workshop, or copy the built `RarityRecolor` folder (`RarityRecolor.dll`, `meitou.json`, `RarityRecolor.mod`) into `Kenshi/mods/`. Requires Meitou 0.31 or later.

## Build

Needs the .NET SDK and the `Meitou.References` NuGet package (version in `Directory.Build.props`). `dotnet build` copies the result into `Kenshi/mods/RarityRecolor` if the Kenshi folder is found (set `KENSHI_PATH` otherwise).

## Notes

Compatibility: it adds to the item cell, the tooltip grade line and the ground item label, so another mod that changes the same things may clash. Not heavily tested: please report bugs as issues. If you want to use this mod as part of a compilation, feel free to, with a credit.
