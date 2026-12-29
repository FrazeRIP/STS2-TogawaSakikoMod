using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using TogawaSakiko.NativeCode.Models.Powers;

namespace TogawaSakiko.NativeCode.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeDamageReceived))]
internal static class HypeBeforeDamageBlockLossPatch
{
    private static void Postfix(
        IRunState runState,
        ICombatState? combatState,
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        ref Task __result)
    {
        __result = PreparePreventionAsync(__result, runState, combatState, target, amount, props, dealer, cardSource);
    }

    private static async Task PreparePreventionAsync(
        Task hooks,
        IRunState runState,
        ICombatState? combatState,
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        await hooks;

        // Native damage uses the pet owner's block when the target is a pet.
        Creature blockOwner = target.PetOwner?.Creature ?? target;
        HypePower? hype = blockOwner.GetPower<HypePower>();
        if (props.HasFlag(ValueProp.Unblockable))
        {
            return;
        }

        decimal blockDamage = DamageReachingBlock(runState, combatState, target, amount, props, dealer, cardSource);
        if (blockDamage < 1m ||
            !HypeBlockLossPolicy.CanPreventExplicitLoss(
                CombatManager.Instance.IsInProgress,
                CombatManager.Instance.IsEnding,
                blockOwner.IsDead,
                blockOwner.Block,
                blockDamage,
                hype?.Amount ?? 0))
        {
            return;
        }

        // Finish the native power command before damage continues, including its
        // hooks and final-stack removal. Arm only afterwards so nested damage
        // during those hooks cannot take this hit's prevention.
        await hype!.ConsumeOneAsync();
        HypeDamageBlockLossPatch.Arm(blockOwner);
    }

    // Since game v0.113.0 CreatureCmd.Damage lets a pre-block target (the Wuppy pet) take
    // powered attacks on its owner before block, and only its overkill reaches block.
    // Mirror that step so a hit Wuppy fully absorbs does not spend Hype.
    private static decimal DamageReachingBlock(
        IRunState runState,
        ICombatState? combatState,
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        // Native passes the unmodified amount here; Wuppy's redirect ignores it.
        Creature? preBlockTarget = Hook.ModifyPreBlockDamageTarget(combatState, target, amount, props, dealer);
        if (preBlockTarget is null)
        {
            return amount;
        }

        decimal hpLoss = Hook.ModifyHpLost(
            runState, combatState, target, amount, props, dealer, cardSource, HpLossHookPhase.BeforeWuppy, out _);
        int currentHp = preBlockTarget.CurrentHp;
        int absorbed = (int)Math.Clamp(hpLoss, 0m, 999999999m);
        return currentHp > 0 && hpLoss >= currentHp ? Math.Max(absorbed - currentHp, 0) : 0m;
    }
}

[HarmonyPatch(typeof(Creature), nameof(Creature.DamageBlockInternal))]
internal static class HypeDamageBlockLossPatch
{
    private static readonly ConditionalWeakTable<Creature, object> PreventedHits = new();

    internal static void Arm(Creature creature) => PreventedHits.GetOrCreateValue(creature);

    private static bool Prefix(Creature __instance, decimal amount, ValueProp props, ref decimal __result)
    {
        // DamageBlockInternal is the immediate next native operation after the
        // awaited BeforeDamageReceived hook. This reservation belongs to one hit.
        if (!PreventedHits.Remove(__instance))
        {
            return true;
        }

        // Report the normal absorbed damage without subtracting block, so only
        // damage exceeding block reaches HP and no false block-break is emitted.
        __result = props.HasFlag(ValueProp.Unblockable) ? 0m : Math.Min(__instance.Block, amount);
        return false;
    }
}
