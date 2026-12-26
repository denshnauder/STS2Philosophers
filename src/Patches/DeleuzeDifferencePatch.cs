using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class DeleuzeDifferencePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        DeleuzeDifferenceState? saved = shared.DeleuzeDifference;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        if (saved.IsRedesigned)
        {
            if (!fixedEntry || run.CurrentActIndex != 2) return null;
            DeleuzeDifference? rCanonical = TryGetCanonicalEvent();
            return rCanonical is null || run.VisitedEventIds.Contains(rCanonical.Id) ? null : rCanonical;
        }
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !DeleuzeDifferenceFlow.IsRouteConsistent(saved, journey)) return null;
        DeleuzeDifference? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        DeleuzeDifferenceState? saved = shared.DeleuzeDifference;
        DeleuzeDifference? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        // ENC-235: Redesigned Act 3 fixed Deleuze after Act 2 Schelling (holding SchellingSproutingMold or SpinozaGrindingFrame).
        if (fixedEntry
            && run.CurrentActIndex == 2
            && shared.SchellingNature is { IsRedesignedAct2: true, Closed: true, OpensDeleuzeAct3: true }
            && run.Players[0].Relics.Any(r => r is SchellingSproutingMold or SpinozaGrindingFrame))
        {
            if (saved is { Closed: true }) return null;
            string redesignedId = $"DELEUZE_DIFFERENCE:{run.Rng.Seed}:3";
            DeleuzeDifferenceState redesigned = saved is { IsRedesigned: true }
                ? saved
                : DeleuzeDifferenceState.CreateRedesigned(redesignedId);
            if (!redesigned.IsUsable()) return null;
            shared.DeleuzeDifference = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Deleuze Act 3 fixed.");
            return canonical;
        }
        if (fixedEntry)
        {
            if (journey is null || run.CurrentActIndex != 2
                || !journey.CompletedEdgeIds.Contains(DeleuzeDifferenceState.FixedRequiredEdgeId)
                || journey.LastFixedAct != 3) return null;
            WesternRouteGraph fixedGraph = WesternRouteGraph.LoadEmbedded();
            if (!fixedGraph.GetEligibleEdges(journey, "Fixed")
                .Any(edge => edge.EdgeId == DeleuzeDifferenceState.FixedCompletionEdgeId)) return null;
            var fixedCandidate = saved ?? DeleuzeDifferenceState.CreateAt(
                $"DELEUZE_DIFFERENCE:{run.Rng.Seed}:3", 3,
                DeleuzeDifferenceState.FixedCompletionEdgeId, fixedMode: true);
            if (saved is not null && !saved.EdgeCommitted && !saved.QuestionDeclined
                && !saved.FixedDeclined && !saved.Closed)
            {
                fixedCandidate.FixedMode = true;
                fixedCandidate.ActIndex = 3;
                fixedCandidate.EdgeId = DeleuzeDifferenceState.FixedCompletionEdgeId;
            }
            if (!DeleuzeDifferenceFlow.IsRouteConsistent(fixedCandidate, journey)) return null;
            shared.DeleuzeDifference = fixedCandidate;
            Log.Info("[STS2Philosophers] Presenting Deleuze's difference room.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Question")
            .Any(edge => edge.EdgeId == DeleuzeDifferenceState.CompletionEdgeId);
        DeleuzeDifferenceTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            DeleuzeDifferenceState.RequiredEdgeId.Length == 0
                || journey?.CompletedEdgeIds.Contains(DeleuzeDifferenceState.RequiredEdgeId) == true, edgeEligible,
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && DeleuzeDifferenceFlow.IsRouteConsistent(saved, journey),
            canonical is not null);
        if (!DeleuzeDifferenceTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? DeleuzeDifferenceState.Create($"DELEUZE_DIFFERENCE:{run.Rng.Seed}:3");
        if (journey is null || !DeleuzeDifferenceFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.DeleuzeDifference = candidate;
        Log.Info("[STS2Philosophers] Presenting Marx's alienation question.");
        return canonical;
    }

    private static DeleuzeDifference? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<DeleuzeDifference>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] DeleuzeDifference is unavailable: {exception}");
            return null;
        }
    }
}
