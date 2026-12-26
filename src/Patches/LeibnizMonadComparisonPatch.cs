using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class LeibnizMonadComparisonPatch
{
    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        LeibnizMonadComparisonState? saved = shared.LeibnizMonadComparison;
        LeibnizMonadComparison? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        // ENC-235: Redesigned Act 2 question after Act 2 Spinoza adopted cause chain (holding SpinozaGrindingFrame).
        if (!FixedEntryScope.Active
            && run.CurrentActIndex == 1
            && shared.SpinozaCauseNetwork is { IsRedesignedHeraclitusAct2: true, Closed: true, OpensLeibnizAct2Question: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<SpinozaGrindingFrame>()) is not null)
        {
            if (saved is { Closed: true }) return null;
            string redesignedId = $"LEIBNIZ_MONAD_COMPARISON:{run.Rng.Seed}:2";
            LeibnizMonadComparisonState redesigned = saved is { IsRedesigned: true }
                ? saved
                : LeibnizMonadComparisonState.CreateRedesigned(redesignedId);
            if (!redesigned.IsUsable()) return null;
            shared.LeibnizMonadComparison = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Leibniz Act 2 question.");
            return canonical;
        }

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Question")
            .Any(edge => edge.EdgeId == LeibnizMonadComparisonState.CompletionEdgeId);
        LeibnizMonadComparisonTriggerContext context = new(
            RunManager.Instance.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.HasCompletedCombatAfter(run,
                ModelDb.GetId<SpinozaCauseNetwork>(), "SPINOZA_CAUSE_NETWORK"),
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(LeibnizMonadComparisonState.RequiredEdgeId) == true,
            edgeEligible,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            saved is not null && journey is not null
                && LeibnizMonadComparisonFlow.IsRouteConsistent(saved, journey),
            canonical is not null);
        if (!LeibnizMonadComparisonTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved ?? LeibnizMonadComparisonState.Create(
            $"LEIBNIZ_MONAD_COMPARISON:{run.Rng.Seed}:2");
        if (journey is null || !LeibnizMonadComparisonFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.LeibnizMonadComparison = candidate;

        Log.Info("[STS2Philosophers] Presenting Leibniz's monad comparison.");
        return canonical;
    }

    private static LeibnizMonadComparison? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<LeibnizMonadComparison>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] LeibnizMonadComparison is unavailable: {exception}");
            return null;
        }
    }
}
