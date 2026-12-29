# Togawa Sakiko for Slay the Spire 2

A character mod that adds Togawa Sakiko, from *BanG Dream! Ave Mujica*, to Slay the Spire 2. She has her own cards, powers, relics and potions, in English and Simplified Chinese.

This is a port of the [original Slay the Spire mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3359249284) ([source](https://github.com/FrazeRIP/STS-TogawaSakikoMod)), rebuilt on the game's own systems with reworked cards.

## Status

- Version **0.2.0-beta.1**, in development. It needs Slay the Spire 2 **v0.113.0**, from Steam's `public-beta` branch. Later beta versions haven't been tested.
- It doesn't run on game v0.111.0. For that version, use the [0.1.3 source](https://github.com/FrazeRIP/STS2-TogawaSakikoMod/tree/c511912).
- Single-player runs are playable from start to finish.
- Some artwork is still placeholder.
- The original mod's custom acts, enemies and endings are not part of this port.

See the [current state](docs/CURRENT_STATE.md) for the full list of what works, and the [v0.113.0 port notes](docs/GAME_V0113_BETA_PORT.md) for what changed and what was tested.

## Install

1. Close the game.
2. Copy the `TogawaSakiko` folder into the game's `mods` folder. It holds three files: `TogawaSakiko.dll`, `TogawaSakiko.json` and `TogawaSakiko.pck`.
3. Start the game with mods enabled and pick Togawa Sakiko.

No other mods are needed. When you update, replace all three files together.

## Build from source

You need Windows, the .NET 9 SDK, MegaDot 4.5.1 (Mono) and a copy of Slay the Spire 2.

1. In `TogawaSakiko/`, copy `local.props.example` to `local.props` and set your game and MegaDot paths.
2. Build and package the mod from the repository root:

```powershell
dotnet build .\TogawaSakiko\TogawaSakiko.csproj -c Release
dotnet msbuild .\TogawaSakiko\TogawaSakiko.csproj -t:PackNativeMod -p:Configuration=Release
```

3. Check the package:

```powershell
.\tools\Test-NativePackage.ps1 -PackagePath .\TogawaSakiko\artifacts\stage\TogawaSakiko
```

The finished mod is in `TogawaSakiko/artifacts/stage/TogawaSakiko`.

## Working on the code

- Only `TogawaSakiko/NativeCode/` is compiled. `TogawaSakiko/TogawaSakikoCode/` is kept as reference from the earlier version.
- [Confirmed mechanics](docs/STS2_MECHANICS_CONFIRMED.md) is the authority on how cards and powers should behave.
- [Architecture](docs/ARCHITECTURE.md) and the [port workflow](docs/NATIVE_FIRST_PORT_WORKFLOW.md) cover the rest.

## Credits

Made by [Project Despair](https://projectdespair.com/). This is an unofficial fan project, not affiliated with Mega Crit or Bushiroad.

## License

**Only the source code is open source**, under the [MIT License](LICENSE).

Everything else, including artwork, animations, audio, text and translations, is **all rights reserved** by Project Despair or its respective owners. Please don't copy, modify or reuse it without permission.
