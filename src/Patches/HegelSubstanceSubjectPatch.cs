using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class HegelSubstanceSubjectPatch
{
    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        HegelSubstanceSubjectState? saved = shared.HegelSubstanceSubject;
        HegelSubstanceSubject? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        // ENC-235: Redesigned Act 3 fixed Hegel (Entity & Subject) after Leibniz Act 2 question turn.
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && shared.LeibnizMonadComparison is { IsRedesigned: true, Closed: true, OpensHegelAct3: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<SpinozaGrindingFrame>()) is not null)
        {
            if (saved is { Closed: true }) return null;
            string redesignedId = $"HEGEL_SUBSTANCE_SUBJECT:{run.Rng.Seed}:3";
            HegelSubstanceSubjectState redesigned = saved is { IsRedesigned: true }
                ? saved
                : HegelSubstanceSubjectState.CreateRedesigned(redesignedId);
            if (!redesigned.IsUsable()) return null;
            shared.HegelSubstanceSubject = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Hegel (Entity & Subject) Act 3 fixed.");
            return canonical;
        }

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        // A run the first act's question turned onto Kant meets Hegel a whole act
        // before the line would otherwise place him, and by that turn rather than by
        // the comparison the line normally puts in front of him.
        bool turned = journey is not null && journey.TurnedAct == 1;
        string adoptEdge = turned
            ? HegelSubstanceSubjectState.TurnedAdoptEdgeId
            : HegelSubstanceSubjectState.CompletionEdgeId;
        string requiredEdge = turned
            ? HegelSubstanceSubjectState.TurnedRequiredEdgeId
            : HegelSubstanceSubjectState.RequiredEdgeId;
        // The act the room belongs to: the one right after the turn, or the line's own
        // third act.  A turned run still reaches that third act.
        int actIndex = turned && run.CurrentActIndex == 1 ? 2 : 3;
        // A line that hands Hegel over from Kant in its third act uses Kant's handover,
        // not the one the nature line hands him over from Spinoza with.
        string sourceNode = turned
            ? HegelSubstanceSubjectState.TurnedSourceNodeId
            : HegelSubstanceSubjectState.SourceNodeId;
        if (!turned && journey?.CurrentNodeId == HegelSubstanceSubjectState.TurnedSourceNodeId)
        {
            requiredEdge = HegelSubstanceSubjectState.TurnedRequiredEdgeId;
            adoptEdge = HegelSubstanceSubjectState.TurnedAdoptEdgeId;
            sourceNode = HegelSubstanceSubjectState.TurnedSourceNodeId;
        }
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Fixed")
            .Any(edge => edge.EdgeId == adoptEdge);
        HegelSubstanceSubjectTriggerContext context = new(
            RunManager.Instance.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            turned || journey?.CurrentNodeId == HegelSubstanceSubjectState.TurnedSourceNodeId
            || NativeQuestionNodeEvents.HasCompletedCombatAfterAcrossActs(run,
                ModelDb.GetId<LeibnizMonadComparison>(), "LEIBNIZ_MONAD_COMPARISON"),
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(requiredEdge) == true,
            edgeEligible,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            saved is not null && journey is not null
                && HegelSubstanceSubjectFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            turned,
            actIndex,
            sourceNode);
        if (!HegelSubstanceSubjectTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved;
        if (candidate is null)
        {
            candidate = HegelSubstanceSubjectState.Create($"HEGEL_SUBSTANCE_SUBJECT:{run.Rng.Seed}:3");
            candidate.ActIndex = actIndex;
            candidate.RequiredEdge = requiredEdge;
            candidate.AdoptEdge = adoptEdge;
            candidate.AdoptedNode = sourceNode == HegelSubstanceSubjectState.TurnedSourceNodeId
                ? HegelSubstanceSubjectState.TurnedAdoptedNodeId
                : HegelSubstanceSubjectState.AdoptedNodeId;
            candidate.SourceNode = sourceNode;
        }
        if (journey is null || !HegelSubstanceSubjectFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.HegelSubstanceSubject = candidate;

        Log.Info("[STS2Philosophers] Presenting Hegel's substance-as-subject question.");
        return canonical;
    }

    private static HegelSubstanceSubject? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<HegelSubstanceSubject>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] HegelSubstanceSubject is unavailable: {exception}");
            return null;
        }
    }
}
