# Game v0.113.0 beta port

Audit date: 2026-11-12. From STS2 `v0.111.0` (`41cef1ea`) to public-beta `v0.113.0` (`16ac0fe3`, built 2026-11-12). The engine executable is byte-identical between the two builds; only game code and the game PCK changed. The main Steam branch stays on v0.111.0 until Mega Crit promotes the beta.

This is an uncommitted port in the working tree, not a release. The package version, `ModEntryPoint.TargetGameVersion`/`TargetGameCommit`, the manifest `min_game_version` and the other docs still name v0.111.0.

## What v0.113.0 changed

Official notes: Steam "Beta Patch Notes - v0.113.0". Those relevant to this mod:

- New vanilla character **The Fool** (sixth in `ModelDb.AllCharacters`, with its own card, relic and potion pools and Fool1–5 epochs).
- New modes **Blitz** (no map, its own merchant, five shared ascensions) and **Dread** (needs Ascension 10 on every character). `GameMode` is now `None, Standard, Daily, Dread, Blitz`: `Custom` was removed, and custom runs are `Standard` with the new `IRunState.IsCustomGame` (save migration v20→v21).
- `AmbergrisPower` became the visible `ExtraTurnPower`. New vanilla `EncorePower` (name collision only; IDs differ). New status card `Sadness`.
- Several RNG streams were corrected, and a new `PlayerRngType.NonCombatGeneration` stream was added. Seeded runs, including the AutoSlay test seeds, take different paths than on v0.111.0.
- Inspecting a card shows `BigPortrait`; treasure chests reveal a relic's `BigIcon`.

## Compile breaks (fixed in the working tree)

| Change | Fix |
| --- | --- |
| `RelicModel.IsAllowed` is no longer virtual. It now filters the Blitz and late-Act-3 lists, then calls `protected virtual IsAllowedInternal`. | `AnotherMask`, `BlazingHairband`, `EnchantedHairband` override `IsAllowedInternal`. |
| `AmbergrisPower` removed. | `DazzlingPower`, `SharedDestinyPower` and a mechanics test exclude `ExtraTurnPower`. |
| Static `CardSelectCmd.PushSelector`/`UseSelector` removed; selectors are per player on `RunManager.Instance.CardSelectorStack`. | New `Diagnostics/DiagnosticCardSelectors.cs` pushes on every player's stack (the old run-wide behavior) and wraps `UseLocalSelector`. 35 diagnostic call sites use it. |
| `CardFactory.CreateForMerchant` gained a `blacklist`; `RunState.CreateForNewRun` gained `isCustom`. | Diagnostics pass `[]` and `isCustom: false`. |
| Vanilla `EncorePower` makes the bare name ambiguous. | `using EncorePower = TogawaSakiko.NativeCode.Models.Powers.EncorePower;` in three files. |

## Runtime breaks (fixed in the working tree)

- **Load failure.** `SakikoHurtVoicePatch` targeted the 7-argument `CreatureCmd.Damage(…, IEnumerable<Creature>, …)` overload, which no longer exists. `PatchAll` threw and the bootstrap aborted. Every overload, and `AttackCommand` directly, now funnels into `Damage(…, IEnumerable<DamageTargetData>, …, ModifyDamageHookType)`, so the patch targets that root.
- **Compendium.** `NCardLibraryGrid._unlockedCards` changed from `HashSet<CardModel>` to `HashSet<ModelId>`. The visibility postfix cast threw on every refresh and broke the card library for every character. It now adds IDs.
- **Missing `shortTitle`.** New `CharacterModel.ShortTitle` reads `<Entry>.shortTitle`, used by the Dread select screen and Blitz merchant entries (which pick from all unlocked characters, so vanilla players can hit Sakiko's). Added `Sakiko` / `祥子` to `characters.json` and a startup read in `NativeRuntimeValidationPatch`.

The currently released v0.1.3 package does not load on v0.113.0: a `TypeLoadException` for `AmbergrisPower` aborts the whole mod load. Beta players need a rebuilt package.

## Open decisions (not changed)

1. **Self-applied debuffs last one round less.** `PowerCmd.Apply` now sets `SkipNextDurationTick` on a player debuff only when it is applied during the enemy turn. Amoris (1 Weak) and Timoris (1 Frail) trigger on draw, during Sakiko's turn, so they now expire at the end of the next enemy turn instead of one round later; copied debuffs behave the same. This matches vanilla. To keep the v0.111.0 duration, set `SkipNextDurationTick = true` on a newly created power, as vanilla `Doubt` does. The N3 power-copy and N5 Doloris assertions encode the old rule and fail until this is decided.
2. **Dread unlock now needs Sakiko at A10.** `ProgressSaveManager.UpdateEpochsPostRun` requires A10 stats for every ID in `ModelDb.AllCharacters`, which `CharacterRegistryPatch` extends with Sakiko. With the mod installed, nobody unlocks Dread without Sakiko at A10, and the Daily Run epoch needs at least one Sakiko run. Option: keep Sakiko out of `AllCharacters` while `UpdateEpochsPostRun` runs.
3. **Custom runs now get Ocean of Memories.** `SakikoStartingRoomPatch` and `SakikoMultiplayerNeowPatch` test `GameMode == Standard`, which now includes custom runs. Add `!runState.IsCustomGame` to keep v0.111.0 behavior.
4. **Charismatic Form can copy Dread's `ExplosivePower`** (from `WaterfallGiantDominion`). When Sakiko dies it damages teammates. Add it to `CharismaticFormPower.ExcludedEnemyPowerTypes` and update the N5 pure count (41 → 42).
5. **Hype and Wuppy.** `CreatureCmd.Damage` now lets `Hook.ModifyPreBlockDamageTarget` redirect damage before block; the Wuppy event relic absorbs hits on its owner. `HypeDamageBlockLossPatch` spends Hype from the incoming amount alone, so a hit Wuppy fully absorbs still costs a stack.
6. **Power tooltips on cards show 1 instead of 0.** Canonical powers now format `{Amount}` as 1. 25 `HoverTipFactory.FromPower<T>()` calls without an amount are affected; pass the card's value or drop `{Amount}` per power.
7. **Release line.** One DLL cannot target both builds (relic overrides, removed types, changed patch targets). Either keep `main` on v0.111.0 and port on a branch for a separate beta package, or add a build property with `#if` at the roughly twelve divergent sites.

## Lower-priority notes

- Final-boss purge rewards (Masquerade Mask, Moment Memory) are now shown; v0.111.0 dropped `ExtraRewards` on the final boss.
- `SakikoDarkstonePeriaptExclusionPatch` rolls `PlayerRng.Rewards` during an event; vanilla moved such rolls to `NonCombatGeneration`.
- Opportunities: `CharacterModel.DeathSfx` is now virtual (could replace the `get_DeathSfx` patch); `DreadNameColor`/`DreadBgBrightness`/`DreadBgContrast`; card `PortraitPngPath` for high-resolution inspect art.
- Neow's `DONE.POSITIVE`/`DONE.CURSED` pages were removed; the `"NEOW."` branch in `SakikoStartingRoomPatch` text redirect is dead code.
- Sakiko joins Dread's character rotation, last in order.

## Test harness

- N6's pure assertion count is data-dependent: the status loop gained `Sadness`, so it is 181, not the 179 in `Invoke-NativeN6ContractTest.ps1`.
- Under the new RNG, seed `N6SAKIKO001` offers a second A Split Moment, which re-runs the N6 contract in a later combat with 2 Strength; its Orange Milk Jelly damage check then fails. The first pass succeeds. The contract should run once per run.
- `artifacts/*/game` copies hold the v0.111.0 PCK but junction `data_sts2_windows_x86_64` to the Steam install, which now holds the v0.113.0 `sts2.dll`. They are invalid for either version.

## Verification (isolated copy `artifacts/v0113-port/game`)

Passed on the final working-tree package:

- `Test-NativePackage.ps1`.
- Loader smoke in eng and zhs: all patches apply; startup validation and the N3 (31), N5 (608), N6 (181) and N7 audio (18) pure suites pass.
- N4 catalog in eng and zhs.
- `Invoke-Sts2MechanicsTests.ps1`, `Invoke-NativeGameplaySmokeTest.ps1` (Sakiko combat/save/reload and the vanilla Ironclad regression), `Invoke-NativeStartingRoomTest.ps1 -Choice 0`, `Invoke-AncientRewardTests.ps1`.

Failed, for the causes above:

- N3 and N5 stop at the player-debuff duration assertions (decision 1). Later scenarios in those runs were not reached.
- N6 fails on the assertion count literal and the re-triggered contract (see Test harness).

Not run: multiplayer, N7 full run, Blitz or Dread runs as Sakiko, and an in-game look at the eight-button character select and the card library filters.
