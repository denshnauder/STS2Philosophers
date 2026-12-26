using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class FoucaultPowerPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        FoucaultPowerState? saved = shared.FoucaultPower;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !FoucaultPowerFlow.IsRouteConsistent(saved, journey)) return null;
        FoucaultPower? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        FoucaultPowerState? saved = shared.FoucaultPower;
        FoucaultPower? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-234: Redesigned Act 2 fixed Foucault after Act 1 ? Nietzsche (holding NietzscheRecarvedPriceTag).
        if (FixedEntryScope.Active && run.CurrentActIndex == 1 && journey is not null
            && shared.NietzscheRevaluation is { IsRedesigned: true, OpensFoucaultAct2: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>()) is not null)
        {
            var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                ? saved
                : FoucaultPowerState.CreateRedesignedAct2($"FOUCAULT_POWER:{run.Rng.Seed}:2");
            if (!FoucaultPowerFlow.IsRouteConsistent(act2, journey)) return null;
            shared.FoucaultPower = act2;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Foucault after Act 1 ? Nietzsche.");
            return canonical;
        }

        // ENC-234: Redesigned Act 3 fixed Foucault after Act 2 Nietzsche (holding NietzscheRecarvedPriceTag or RousseauUncarvedStone).
        if (FixedEntryScope.Active && run.CurrentActIndex == 2 && journey is not null
            && shared.NietzscheRevaluation is { IsRedesigned: true, OpensFoucaultAct3: true }
            && (run.Players[0].GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) is not null))
        {
            var act3 = saved is { IsRedesigned: true, ActIndex: 3 }
                ? saved
                : FoucaultPowerState.CreateRedesignedAct3($"FOUCAULT_POWER:{run.Rng.Seed}:3");
            if (!FoucaultPowerFlow.IsRouteConsistent(act3, journey)) return null;
            shared.FoucaultPower = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Foucault after Act 2 Nietzsche.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "MICHEL_FOUCAULT" ? 2
                : route.ActThreeFigure == "MICHEL_FOUCAULT" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        // A first-act Nietzsche turn places Foucault in act two, ahead of
        // the unturned table's third-act position.
        if (journey is { TurnedAct: 1, RouteId: "GENEALOGY_AND_POWER" }
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_180")) routeAct = 2;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == FoucaultPowerState.AdoptedNodeId)
                .OrderByDescending(edge => edge.RouteIds?.Contains(journey!.RouteId) == true)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? FoucaultPowerState.CompletionEdgeId
            : FoucaultPowerState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        FoucaultPowerTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, FoucaultPowerState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && FoucaultPowerFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!FoucaultPowerTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? FoucaultPowerState.CreateAt($"FOUCAULT_POWER:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !FoucaultPowerFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.FoucaultPower = candidate;
        Log.Info("[STS2Philosophers] Presenting Mill's harm question.");
        return canonical;
    }

    private static FoucaultPower? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<FoucaultPower>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] FoucaultPower is unavailable: {exception}");
            return null;
        }
    }
}
