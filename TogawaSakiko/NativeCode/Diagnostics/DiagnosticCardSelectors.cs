using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace TogawaSakiko.NativeCode.Diagnostics;

/// <summary>
/// Game v0.113.0 moved automated card selectors from static stacks on <c>CardSelectCmd</c>
/// to the per-player <see cref="RunManager.CardSelectorStack"/>. <see cref="Push"/> keeps the
/// old run-wide <c>CardSelectCmd.PushSelector</c> behavior by stacking the selector for every player.
/// </summary>
internal static class DiagnosticCardSelectors
{
    public static IDisposable Push(ICardSelector selector)
    {
        RunManager manager = RunManager.Instance;
        IReadOnlyList<Player> players = manager.DebugOnlyGetState()?.Players
            ?? throw new InvalidOperationException("A card selector needs an active run.");
        List<IDisposable> scopes = players.Select(player => manager.CardSelectorStack.PushSelector(player, selector)).ToList();
        return new Scope(scopes);
    }

    public static IDisposable UseLocal(ICardSelector selector) =>
        RunManager.Instance.CardSelectorStack.UseLocalSelector(selector);

    private sealed class Scope(List<IDisposable> scopes) : IDisposable
    {
        public void Dispose()
        {
            for (int i = scopes.Count - 1; i >= 0; i--)
            {
                scopes[i].Dispose();
            }
        }
    }
}
