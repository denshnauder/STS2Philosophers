using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class PopperFalsificationPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null
            || shared.PopperFalsification is not { } saved || saved.Closed || !saved.IsUsable()) return null;
        if (shared.WesternJourney is not { } journey
            || !PopperFalsificationFlow.IsRouteConsistent(saved, journey)) return null;
        PopperFalsification? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        return canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || run.Players.Count != 1 || run.CurrentActIndex is not (1 or 2)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            return null;

        WesternJourneyState? journey = shared.WesternJourney;
        PopperFalsification? canonical = TryGetCanonicalEvent();
        if (journey is null || canonical is null || run.VisitedEventIds.Contains(canonical.Id)
            || journey.RetainedEnding) return null;

        int actIndex = run.CurrentActIndex == 1 ? 2 : 3;
        PopperFalsificationState? saved = shared.PopperFalsification;
        if (saved is { Closed: true } || saved is not null && !saved.IsUsable()) return null;

        // ENC-236: Redesigned Act 2 question after Act 2 Newton (holding BaconCounterexampleBox or NewtonTideRuler).
        if (!FixedEntryScope.Active
            && run.CurrentActIndex == 1
            && shared.NewtonTwoSites is { IsRedesignedAct2: true, OpensKuhnAndPopper: true }
            && run.Players[0].Relics.Any(r => r is BaconCounterexampleBox or NewtonTideRuler))
        {
            var redesigned = saved is { IsRedesigned: true }
                ? saved
                : PopperFalsificationState.CreateRedesignedAct2($"POPPER_FALSIFICATION:{run.Rng.Seed}:2");
            if (!redesigned.IsUsable()) return null;
            shared.PopperFalsification = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Popper Act 2 question.");
            return canonical;
        }
        var candidate = saved is not null && saved.ActIndex == actIndex
            ? saved
            : PopperFalsificationState.CreateAt($"POPPER_FALSIFICATION:{run.Rng.Seed}:{actIndex}", actIndex);
        if (!PopperFalsificationFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.PopperFalsification = candidate;

        Log.Info(actIndex == 2
            ? "[STS2Philosophers] Presenting Popper's dangerous prediction after Newton."
            : "[STS2Philosophers] Presenting Popper's dangerous prediction at Bacon's terminal node.");
        return canonical;
    }

    private static PopperFalsification? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<PopperFalsification>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] PopperFalsification is unavailable: {exception}");
            return null;
        }
    }
}
