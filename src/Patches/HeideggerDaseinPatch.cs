using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class HeideggerDaseinPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        HeideggerDaseinState? saved = shared.HeideggerDasein;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !HeideggerDaseinFlow.IsRouteConsistent(saved, journey)) return null;
        HeideggerDasein? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        HeideggerDaseinState? saved = shared.HeideggerDasein;
        HeideggerDasein? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 2 or Act 3 fixed Heidegger after Husserl Appearance (holding HusserlEpocheClip).
        if (fixedEntry && journey is not null
            && run.Players[0].GetRelicById(ModelDb.GetId<HusserlEpocheClip>()) is not null)
        {
            bool act2Entry = run.CurrentActIndex == 1
                && shared.HusserlEpoche is { IsRedesigned: true, OpensHeideggerAct2: true };
            bool act3Entry = run.CurrentActIndex == 2
                && shared.HusserlEpoche is { IsRedesigned: true, OpensHeideggerAct3: true };
            if (act2Entry || act3Entry)
            {
                int actNumber = act2Entry ? 2 : 3;
                var redesigned = saved ?? HeideggerDaseinState.CreateRedesignedAt(
                    $"HEIDEGGER_DASEIN:{run.Rng.Seed}:{actNumber}", actNumber);
                if (!HeideggerDaseinFlow.IsRouteConsistent(redesigned, journey)) return null;
                shared.HeideggerDasein = redesigned;
                Log.Info($"[STS2Philosophers] Presenting redesigned Act {actNumber} fixed Heidegger after Husserl.");
                return canonical;
            }
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "MARTIN_HEIDEGGER" ? 2
                : route.ActThreeFigure == "MARTIN_HEIDEGGER" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        // The early first-act Husserl question places Heidegger in the second act.
        if (journey is { RouteId: "APPEARANCE_AND_INTERPRETATION" } && run.CurrentActIndex == 1
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_160")) routeAct = 2;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == HeideggerDaseinState.AdoptedNodeId)
                // A route handover (164) must win over the legacy edge (073) to
                // the same figure; Gadamer's fixed room requires that handover.
                .OrderByDescending(edge => edge.RouteIds?.Contains(journey!.RouteId) == true)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? HeideggerDaseinState.CompletionEdgeId
            : HeideggerDaseinState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        HeideggerDaseinTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, HeideggerDaseinState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && HeideggerDaseinFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!HeideggerDaseinTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? HeideggerDaseinState.CreateAt($"HEIDEGGER_DASEIN:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !HeideggerDaseinFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.HeideggerDasein = candidate;
        Log.Info("[STS2Philosophers] Presenting Heidegger's Dasein room.");
        return canonical;
    }

    private static HeideggerDasein? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<HeideggerDasein>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] HeideggerDasein is unavailable: {exception}");
            return null;
        }
    }
}
