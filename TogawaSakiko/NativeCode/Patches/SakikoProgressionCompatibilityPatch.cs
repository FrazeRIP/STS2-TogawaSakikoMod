using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Managers;
using TogawaSakiko.NativeCode.Diagnostics;
using SakikoCharacter = TogawaSakiko.NativeCode.Models.Characters.TogawaSakiko;

namespace TogawaSakiko.NativeCode.Patches;

internal static class SakikoProgressionCompatibility
{
    public static bool ShouldRunBaseGameEpochLogic(Player localPlayer, string checkName)
    {
        if (localPlayer.Character is not SakikoCharacter)
        {
            return true;
        }

        NativeSmokeTrace.N7Info(
            $"skipped base-game {checkName} because Sakiko ships with her complete card, relic, and potion pools unlocked.");
        return false;
    }
}

// Since game v0.113.0 the Daily Run, Dread and Orobas epochs need stats for every character
// in ModelDb.AllCharacters, and Dread needs Ascension 10 on each. Count vanilla characters
// only, so installing the mod does not gate those unlocks behind Sakiko.
[HarmonyPatch(typeof(ProgressSaveManager), "UpdateEpochsPostRun")]
internal static class SakikoAllCharactersEpochPatch
{
    // Diagnostic runs narrow AllCharacters to Sakiko alone; an empty list would vacuously
    // satisfy the Dread check, so keep the input then.
    internal static IEnumerable<CharacterModel> UnlockCountedCharacters(IEnumerable<CharacterModel> characters)
    {
        List<CharacterModel> vanilla = characters.Where(character => character is not SakikoCharacter).ToList();
        return vanilla.Count > 0 ? vanilla : characters;
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo allCharacters = AccessTools.PropertyGetter(typeof(ModelDb), nameof(ModelDb.AllCharacters));
        MethodInfo filter = AccessTools.Method(typeof(SakikoAllCharactersEpochPatch), nameof(UnlockCountedCharacters));
        int matches = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            yield return instruction;
            if (instruction.Calls(allCharacters))
            {
                matches++;
                yield return new CodeInstruction(OpCodes.Call, filter);
            }
        }
        if (matches != 1)
        {
            throw new InvalidOperationException($"Post-run epoch checks expected one character enumeration, found {matches}.");
        }
    }
}

[HarmonyPatch(typeof(ProgressSaveManager), "ObtainCharUnlockEpoch")]
internal static class SakikoActEpochCompatibilityPatch
{
    private static bool Prefix(Player localPlayer)
    {
        return SakikoProgressionCompatibility.ShouldRunBaseGameEpochLogic(localPlayer, "act epoch lookup");
    }
}

[HarmonyPatch(typeof(ProgressSaveManager), "CheckFifteenBossesDefeatedEpoch")]
internal static class SakikoBossEpochCompatibilityPatch
{
    private static bool Prefix(Player localPlayer)
    {
        return SakikoProgressionCompatibility.ShouldRunBaseGameEpochLogic(localPlayer, "boss milestone epoch lookup");
    }
}

[HarmonyPatch(typeof(ProgressSaveManager), "CheckFifteenElitesDefeatedEpoch")]
internal static class SakikoEliteEpochCompatibilityPatch
{
    private static bool Prefix(Player localPlayer)
    {
        return SakikoProgressionCompatibility.ShouldRunBaseGameEpochLogic(localPlayer, "elite milestone epoch lookup");
    }
}
