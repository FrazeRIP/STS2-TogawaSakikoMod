# Game v0.113.0 beta port

Audit date: 2026-11-12. From STS2 `v0.111.0` (`41cef1ea`) to public-beta `v0.113.0` (`16ac0fe3`, built 2026-11-12). The engine executable is byte-identical between the two builds; only game code and the game PCK changed. The main Steam branch stays on v0.111.0 until Mega Crit promotes the beta.

The port was developed on branch `game-v0.113-port` and merged into `main` on 2026-12-29, before the beta was promoted. One DLL cannot load on both builds, so v0.111.0 needs the 0.1.3 source at commit `c511912`. `main` now builds package `0.2.0-beta.1` (csproj `Version`/`InformationalVersion`, manifest `version`, `ModEntryPoint.ModVersion`), targets `v0.113.0`/`16ac0fe3` in `ModEntryPoint`, and declares `min_game_version` `0.113.0`, so the game refuses it on v0.111.0 instead of failing to load it. The phase docs, generators and catalog baselines still name v0.111.0 as their historical target.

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

## Behavior decisions (applied 2026-11-12)

1. **Self-applied debuffs follow the new vanilla rule.** `PowerCmd.Apply` now sets `SkipNextDurationTick` on a player debuff only when it is applied during the enemy turn. Amoris (1 Weak) and Timoris (1 Frail) trigger on draw, during Sakiko's turn, so they now expire at the end of the next enemy turn instead of one round later; copied debuffs behave the same. Kept as vanilla. The N3 power-copy and N5 Doloris/Oblivionis checks now expect the skip exactly when the debuff is applied on the enemy turn.
2. **Vanilla unlocks ignore Sakiko.** `ProgressSaveManager.UpdateEpochsPostRun` requires stats for every ID in `ModelDb.AllCharacters` (which `CharacterRegistryPatch` extends with Sakiko) for the Daily Run, Dread and Orobas epochs, and A10 on each for Dread. `SakikoAllCharactersEpochPatch` transpiles that single read to vanilla characters only, so installing the mod does not gate those unlocks behind Sakiko. Diagnostic runs that narrow `AllCharacters` to Sakiko alone keep the unfiltered list, since an empty list would satisfy the Dread check vacuously.
3. **Custom runs keep vanilla Neow.** `SakikoStartingRoomPatch` and `SakikoMultiplayerNeowPatch` also require `!IsCustomGame`, since custom runs are now `GameMode.Standard`.
4. **Charismatic Form does not copy `ExplosivePower`** (applied by Dread's `WaterfallGiantDominion`; on its owner's death it damages every living player creature, which would hit Sakiko's teammates). Added to `ExcludedEnemyPowerTypes`; the N5 pure check expects 42 types.
5. **Hype is not spent on hits Wuppy absorbs.** `CreatureCmd.Damage` now lets `Hook.ModifyPreBlockDamageTarget` redirect powered attacks on Wuppy's owner to the pet before block, and only the overkill reaches block. The Hype `BeforeDamageReceived` postfix mirrors that step (`ModifyPreBlockDamageTarget`, then `ModifyHpLost` in the `BeforeWuppy` phase) and spends Hype only when at least 1 damage would reach block. Not exercised in game: no test obtains Wuppy.

## Checked, no change needed

- **Canonical power tooltips.** `PowerModel.GetDumbHoverTip` now formats `{Amount}` as 1 instead of 0 on canonical models; live combat tooltips still use the real stack count. The mod's amount-less `HoverTipFactory.FromPower<T>()` calls cover only Dazzling, Hype, Melodia and Ardor, whose eng and zhs `description` strings contain no `{Amount}`, plus vanilla Strength, Thorns and MonsterDivinity, which now render as they do on vanilla cards. The 24 mod powers whose `description` uses `{Amount}` appear only as live combat tooltips, so no visible text changes. A future amount-less tooltip for one of those powers would show 1; pass the card's value then.

## Game source

`X:\Projects\SlayTheSpire2\Recovered\v0.113.0-16ac0fe3` is a GDRE v2.5.0-beta.4 full recovery of this build (same tool and layout as `v0.111.0-41cef1ea`), made from the isolated copy's PCK with `--csharp-assembly` pinned to the audited `sts2.dll` (SHA-256 `a6cc282c…`). GDRE extracted all 17,357 PCK files without errors and wrote the decompiled C# (3,921 files) and GDScript (56 files), then crashed in its final step that compiles the recovered C# project; the tree therefore has no `.godot` build cache. The only directories it lacks compared with the v0.111.0 tree are the nine that v0.113.0 removed. The local, gitignored `CLAUDE.md` names it as the API source for this branch.

## Lower-priority notes

- Final-boss purge rewards (Masquerade Mask, Moment Memory) are now shown; v0.111.0 dropped `ExtraRewards` on the final boss.
- `SakikoDarkstonePeriaptExclusionPatch` rolls `PlayerRng.Rewards` during an event; vanilla moved such rolls to `NonCombatGeneration`.
- Opportunities: `CharacterModel.DeathSfx` is now virtual (could replace the `get_DeathSfx` patch); `DreadNameColor`/`DreadBgBrightness`/`DreadBgContrast`; card `PortraitPngPath` for high-resolution inspect art.
- Neow's `DONE.POSITIVE`/`DONE.CURSED` pages were removed; the `"NEOW."` branch in `SakikoStartingRoomPatch` text redirect is dead code.
- Sakiko joins Dread's character rotation, last in order.

## Test harness

- N6's pure assertion count is data-dependent: the status loop gained `Sadness`, so `Invoke-NativeN6ContractTest.ps1` now expects 181.
- Under the new RNG, seed `N6SAKIKO001` offers a second A Split Moment, which re-ran the N6 contract in a later combat with leftover Strength. The contract now runs once per game process.
- `NCardPlayQueue.OnLocalCardPlayed` now logs `[ERROR]` when a local hand card is enqueued without a hand holder. The N3 visual-queue scenario adds its hand copy with native visuals so it has one.
- `artifacts/*/game` copies hold the v0.111.0 PCK but junction `data_sts2_windows_x86_64` to the Steam install, which now holds the v0.113.0 `sts2.dll`. They are invalid for either version.

## Verification (isolated copy `artifacts/v0113-port/game`)

All passed on the package built from the decisions commit:

- `Test-NativePackage.ps1`.
- Loader smoke in eng and zhs: all patches (including the epoch transpiler) apply; startup validation and the N3 (31), N5 (608), N6 (181) and N7 audio (18) pure suites pass.
- N3, N5 and N6 contracts, including N6's save/reload.
- `Invoke-Sts2MechanicsTests.ps1`, `Invoke-NativeGameplaySmokeTest.ps1` (Sakiko combat/save/reload and the vanilla Ironclad regression), `Invoke-NativeStartingRoomTest.ps1 -Choice 0`, `Invoke-AncientRewardTests.ps1`.
- `Invoke-NativeMultiplayerContractTest.ps1`: vanilla, mixed-host, mixed-client, duplicate and four-player scenarios produced matching checksums and snapshots on every peer.
- `Invoke-NativeN7FullRunTest.ps1`: AutoSlay victory, every lifecycle save reloaded, and the final victory reload passed.
- N4 catalog in eng and zhs (on the earlier port commit; localization has not changed since).

Not covered: a Wuppy hit on Sakiko with Hype, the epoch filter with a real vanilla roster (diagnostic runs narrow `AllCharacters` to Sakiko), a custom run, Blitz or Dread runs as Sakiko, and an in-game look at the eight-button character select and the card library filters.
