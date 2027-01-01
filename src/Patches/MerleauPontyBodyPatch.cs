using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class MerleauPontyBodyPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        MerleauPontyBodyState? saved = shared.MerleauPontyBody;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !MerleauPontyBodyFlow.IsRouteConsistent(saved, journey)) return null;
        MerleauPontyBody? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        MerleauPontyBodyState? saved = shared.MerleauPontyBody;
        MerleauPontyBody? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 2 or Act 3 fixed Merleau-Ponty after Husserl Embodied (holding DescartesThinkingLens).
        if (FixedEntryScope.Active && journey is not null
            && run.Players[0].GetRelicById(ModelDb.GetId<DescartesThinkingLens>()) is not null)
        {
            bool act2Entry = run.CurrentActIndex == 1
                && shared.HusserlEpoche is { IsRedesigned: true, OpensMerleauPontyAct2: true };
            bool act3Entry = run.CurrentActIndex == 2
                && shared.HusserlEpoche is { IsRedesigned: true, OpensMerleauPontyAct3: true };
            if (act2Entry || act3Entry)
            {
                int actNumber = act2Entry ? 2 : 3;
                var redesigned = saved ?? MerleauPontyBodyState.CreateRedesignedAt(
                    $"MERLEAU_PONTY_BODY:{run.Rng.Seed}:{actNumber}", actNumber);
                if (!MerleauPontyBodyFlow.IsRouteConsistent(redesigned, journey)) return null;
                shared.MerleauPontyBody = redesigned;
                Log.Info($"[STS2Philosophers] Presenting redesigned Act {actNumber} fixed Merleau-Ponty after Husserl.");
                return canonical;
            }
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "MAURICE_MERLEAU_PONTY" ? 2
                : route.ActThreeFigure == "MAURICE_MERLEAU_PONTY" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        // The embodied direction at Descartes' first-act question reaches
        // Husserl early; its Merleau room is the second-act handover 195, not
        // the default third-act 103.
        if (journey is { RouteId: "EMBODIED_PERCEPTION" } && run.CurrentActIndex == 1
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_160")) routeAct = 2;
        WesternGraphEdge[] incoming = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == MerleauPontyBodyState.AdoptedNodeId)
                .ToArray()
            : [];
        string edgeId = incoming.FirstOrDefault(edge =>
                edge.RouteIds?.Contains(journey!.RouteId) == true)?.EdgeId
            ?? incoming.FirstOrDefault()?.EdgeId
            ?? MerleauPontyBodyState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        MerleauPontyBodyTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, MerleauPontyBodyState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && MerleauPontyBodyFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!MerleauPontyBodyTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? MerleauPontyBodyState.CreateAt($"MERLEAU_PONTY_BODY:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !MerleauPontyBodyFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.MerleauPontyBody = candidate;
        Log.Info("[STS2Philosophers] Presenting Merleau-Ponty's body room.");
        return canonical;
    }

    private static MerleauPontyBody? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<MerleauPontyBody>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] MerleauPontyBody is unavailable: {exception}");
            return null;
        }
    }
}
