using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class HorkheimerReasonPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        HorkheimerReasonState? saved = shared.HorkheimerReason;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !HorkheimerReasonFlow.IsRouteConsistent(saved, journey)) return null;
        HorkheimerReason? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        HorkheimerReasonState? saved = shared.HorkheimerReason;
        HorkheimerReason? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-234: Redesigned Act 2 fixed Horkheimer after Act 1 ? Marx (holding MarxLaborLedger).
        if (fixedEntry && run.CurrentActIndex == 1 && journey is not null
            && shared.MarxAlienation is { IsRedesigned: true, OpensHorkheimerAct2: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<MarxLaborLedger>()) is not null)
        {
            var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                ? saved
                : HorkheimerReasonState.CreateRedesignedAct2($"HORKHEIMER_REASON:{run.Rng.Seed}:2");
            if (!HorkheimerReasonFlow.IsRouteConsistent(act2, journey)) return null;
            shared.HorkheimerReason = act2;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Horkheimer after Act 1 ? Marx.");
            return canonical;
        }

        // ENC-234: Redesigned Act 3 fixed Horkheimer after Act 2 Marx (holding MarxLaborLedger or RousseauUncarvedStone).
        if (fixedEntry && run.CurrentActIndex == 2 && journey is not null
            && shared.MarxAlienation is { IsRedesigned: true, OpensHorkheimerAct3: true }
            && (run.Players[0].GetRelicById(ModelDb.GetId<MarxLaborLedger>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) is not null))
        {
            var act3 = saved is { IsRedesigned: true, ActIndex: 3 }
                ? saved
                : HorkheimerReasonState.CreateRedesignedAct3($"HORKHEIMER_REASON:{run.Rng.Seed}:3");
            if (!HorkheimerReasonFlow.IsRouteConsistent(act3, journey)) return null;
            shared.HorkheimerReason = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Horkheimer after Act 2 Marx.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "MAX_HORKHEIMER" ? 2
                : route.ActThreeFigure == "MAX_HORKHEIMER" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        if (journey is not null && run.CurrentActIndex == 1
            && (journey.CompletedEdgeIds.Contains("WESTERN_EDGE_083")
                || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_177"))) routeAct = 2;
        string edgeId = HorkheimerReasonState.CompletionEdgeId;
        if (routeAct >= 2)
        {
            string[] order = journey!.CompletedEdgeIds.Contains("WESTERN_EDGE_083")
                ? ["WESTERN_EDGE_178", "WESTERN_EDGE_084"]
                : ["WESTERN_EDGE_084", "WESTERN_EDGE_178"];
            edgeId = graph.GetEligibleEdges(journey, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == HorkheimerReasonState.AdoptedNodeId)
                .OrderBy(edge => Array.IndexOf(order, edge.EdgeId) is var index && index >= 0 ? index : order.Length)
                .Select(edge => edge.EdgeId).FirstOrDefault() ?? HorkheimerReasonState.CompletionEdgeId;
        }
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        HorkheimerReasonTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, HorkheimerReasonState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && HorkheimerReasonFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!HorkheimerReasonTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? HorkheimerReasonState.CreateAt($"HORKHEIMER_REASON:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.OpeningFixedAct == 0)
                candidate.OpeningFixedAct = journey?.LastFixedAct ?? 0;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !HorkheimerReasonFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.HorkheimerReason = candidate;
        Log.Info("[STS2Philosophers] Presenting Horkheimer's reason room.");
        return canonical;
    }

    private static HorkheimerReason? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<HorkheimerReason>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] HorkheimerReason is unavailable: {exception}");
            return null;
        }
    }
}
