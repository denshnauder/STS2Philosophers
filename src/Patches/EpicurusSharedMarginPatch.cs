using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class EpicurusSharedMarginPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectNative(RunState run)
    {
        RunManager manager = RunManager.Instance;

        if (!NativeQuestionNodeEvents.IsEntry(run)) return null;

        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? philosophy) || philosophy is null) return null;
        WesternJourneyState? journey = philosophy.WesternJourney;
        EpicurusSharedMargin? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        EpicurusSharedMarginState? saved = philosophy.EpicurusSharedMargin;
        ActBehaviorState? behavior = philosophy.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        var player = run.Players.Count == 1 ? run.Players[0] : null;

        // ENC-235: Redesigned Act 3 fixed Epicurus ("欲望的边界") after Democritus accepted atoms & void.
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && player is not null
            && philosophy.DemocritusArrangement is { IsRedesigned: true, Closed: true, OpensEmpedoclesAndEpicurus: true }
            && player.Relics.Any(r => r is DemocritusVoidBoard or EmpedoclesFourRootsBox))
        {
            if (saved is { Closed: true }) return null;
            string redesignedId = $"EPICURUS_SHARED_MARGIN:{run.Rng.Seed}:3";
            EpicurusSharedMarginState redesigned = saved is { IsRedesignedDesire: true }
                ? saved
                : EpicurusSharedMarginState.CreateRedesignedDesire(redesignedId);
            if (!redesigned.IsUsable()) return null;
            philosophy.EpicurusSharedMargin = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Epicurus (Desire Boundary) Act 3 fixed.");
            return canonical;
        }

        // ENC-236: Redesigned Act 3 fixed Epicurus ("相互保证") after Plato Common Duty chose Shared Margin (and not switched to Zeno).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && player is not null
            && philosophy.PlatoWholeArrangement is { IsRedesigned: true, Closed: true, ChoseSharedMargin: true }
            && philosophy.DiogenesSelfSufficiency is not { Closed: true, SwitchedToZeno: true }
            && player.GetRelicById(ModelDb.GetId<ProtagorasDualCounter>()) is not null)
        {
            if (saved is { Closed: true }) return null;
            string mutualId = $"EPICURUS_SHARED_MARGIN:{run.Rng.Seed}:3";
            EpicurusSharedMarginState mutual = saved is { IsRedesignedMutual: true }
                ? saved
                : EpicurusSharedMarginState.CreateRedesignedMutual(mutualId);
            if (!mutual.IsUsable()) return null;
            philosophy.EpicurusSharedMargin = mutual;
            Log.Info("[STS2Philosophers] Presenting redesigned Epicurus (Mutual Assurance) Act 3 fixed.");
            return canonical;
        }
        EpicurusSharedMarginTriggerContext context = new(
            manager.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.CompletedEdgeIds.Contains(EpicurusSharedMarginState.RequiredEdgeId) == true,
            LaterActRelicEligibilityRuntime.IsEligible(
                player,
                LaterActCandidateIds.Epicurus,
                run.CurrentActIndex),
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            canonical is not null);
        if (!EpicurusSharedMarginTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved ?? EpicurusSharedMarginState.Create(
            $"EPICURUS_SHARED_MARGIN:{run.Rng.Seed}:3");
        if (!candidate.IsUsable()) return null;
        philosophy.EpicurusSharedMargin = candidate;

        Log.Info("[STS2Philosophers] Presenting Epicurus's act-three shared margin.");
        return canonical;
    }

    private static EpicurusSharedMargin? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<EpicurusSharedMargin>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] EpicurusSharedMargin is unavailable: {exception}");
            return null;
        }
    }
}
