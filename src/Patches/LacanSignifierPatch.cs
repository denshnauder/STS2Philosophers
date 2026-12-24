using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class LacanSignifierPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        LacanSignifierState? saved = shared.LacanSignifier;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !LacanSignifierFlow.IsRouteConsistent(saved, journey)) return null;
        LacanSignifier? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        LacanSignifierState? saved = shared.LacanSignifier;
        LacanSignifier? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 2 or Act 3 fixed Lacan after Freud.
        if (fixedEntry && journey is not null)
        {
            bool hasDreamFolder = run.Players[0].GetRelicById(ModelDb.GetId<FreudDreamFolder>()) is not null;
            bool hasLens = run.Players[0].GetRelicById(ModelDb.GetId<DescartesThinkingLens>()) is not null;
            bool act2Entry = run.CurrentActIndex == 1
                && shared.FreudUnconscious is { IsRedesigned: true, OpensLacanAct2: true }
                && hasDreamFolder;
            bool act3Entry = run.CurrentActIndex == 2
                && shared.FreudUnconscious is { IsRedesigned: true, OpensLacanAct3: true }
                && (hasDreamFolder || hasLens);
            if (act2Entry || act3Entry)
            {
                int actNumber = act2Entry ? 2 : 3;
                var redesigned = saved ?? LacanSignifierState.CreateRedesignedAt(
                    $"LACAN_SIGNIFIER:{run.Rng.Seed}:{actNumber}", actNumber);
                if (!LacanSignifierFlow.IsRouteConsistent(redesigned, journey)) return null;
                shared.LacanSignifier = redesigned;
                Log.Info($"[STS2Philosophers] Presenting redesigned Act {actNumber} fixed Lacan after Freud.");
                return canonical;
            }
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "JACQUES_LACAN" ? 2
                : route.ActThreeFigure == "JACQUES_LACAN" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        // A run the first act's question turned onto Freud already met the figure the
        // route places in this act, so the edge into Lacan is the one an act earlier.
        // Freud's own room consumes the turned handover in act two; only a
        // turn that never produced that room still places Lacan an act early.
        bool turned = journey is not null && journey.TurnedAct == 1
            && shared.FreudUnconscious is null;
        int actForEdge = turned && routeAct >= 2 ? routeAct - 1 : routeAct;
        string sourceNode = LacanSignifierState.SourceNodeId;
        string targetNode = LacanSignifierState.AdoptedNodeId;
        string requiredEdge = LacanSignifierState.RequiredEdgeId;
        bool afterFreud = routeAct == 3 && journey is not null
            && journey.CurrentNodeId == LacanSignifierState.AdoptedNodeId
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_190");
        if (afterFreud)
        {
            sourceNode = LacanSignifierState.AdoptedNodeId;
            targetNode = "JUDITH_BUTLER__SELF_AND_OTHER__CORE";
            requiredEdge = "WESTERN_EDGE_190";
        }
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == actForEdge && edge.ToNodeId == targetNode)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? (afterFreud ? "WESTERN_EDGE_191" : LacanSignifierState.CompletionEdgeId)
            : LacanSignifierState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        LacanSignifierTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible, saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && LacanSignifierFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct,
            // The first act's question can put the run on Freud before the act two
            // handover is walked; the line then runs one act ahead.
            turned);
        if (!LacanSignifierTriggerPolicy.ShouldInsert(context)) return null;
        LacanSignifierState? candidate = saved;
        if (candidate is null)
        {
            if (turned)
            {
                // The turn is the arrival, and the act it happens in is the one the
                // route calls its second.
                candidate = LacanSignifierState.CreateAt($"LACAN_SIGNIFIER:{run.Rng.Seed}:2", 2, edgeId);
                candidate.RequiredEdge = "WESTERN_EDGE_189";
            }
            else if (routeAct >= 2)
                candidate = LacanSignifierState.CreateAt($"LACAN_SIGNIFIER:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
            else
                candidate = LacanSignifierState.Create($"LACAN_SIGNIFIER:{run.Rng.Seed}:2");
        }
        if (candidate is not null && afterFreud)
        {
            candidate.SourceNode = sourceNode;
            candidate.TargetNode = targetNode;
            candidate.RequiredEdge = requiredEdge;
        }
        if (candidate is null || journey is null
            || !LacanSignifierFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.LacanSignifier = candidate;
        Log.Info("[STS2Philosophers] Presenting Lacan's signifier room.");
        return canonical;
    }

    private static LacanSignifier? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<LacanSignifier>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] LacanSignifier is unavailable: {exception}");
            return null;
        }
    }
}
