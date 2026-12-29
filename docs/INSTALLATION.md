# Togawa Sakiko v0.1.0 installation

> Current-state review, 2026-09-07: The original N7 v0.1.0 archive predates the feedback fixes. Build/package current source for the feedback checkpoint. The solo Ocean of Memories event offers Another Mask, The Third Movement and Blazing Hairband. PDB files are optional diagnostics. All generated assets remain placeholders, not completed assets. See [current project state](CURRENT_STATE.md). This update supersedes conflicting current-state claims below; original records are retained as history.

Supported game build: Slay the Spire 2 `v0.111.0` (`41cef1ea`).

Beta package `0.2.0-beta.1` (built from `main` since 2026-12-29) instead requires the Steam `public-beta` branch, game `v0.113.0` (`16ac0fe3`). Its manifest declares `min_game_version` `0.113.0`, so the game refuses it on v0.111.0 with an unsupported-version error. Packages built for v0.111.0 do not load on v0.113.0.

This release is self-contained. BaseLib is not required and should not be copied into the Togawa folder.

## Install

1. Exit Slay the Spire 2.
2. Extract the archive.
3. Copy the extracted `TogawaSakiko` folder into the game's `mods` directory.
4. Confirm the installed folder contains exactly:
   - `TogawaSakiko.dll`
   - `TogawaSakiko.json`
   - `TogawaSakiko.pck`
5. Start the game with mods enabled and select Togawa Sakiko.

For the recorded Windows installation, the final folder is:

```text
Z:\Steam\steamapps\common\Slay the Spire 2\mods\TogawaSakiko
```

When updating, replace all three files together so the DLL, manifest, and PCK remain from the same release.

## Support boundary

- Singleplayer is supported on the recorded game build.
- Multiplayer is not supported or claimed by v0.1.0.
- The nine cards disabled in STS1 are skipped and cannot enter normal generation.
- Custom acts, events, enemies, encounters, intents, endings, cutscenes, and exclusive music are not part of this port.
