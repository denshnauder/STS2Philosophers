using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class SchellingNaturePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        SchellingNatureState? saved = shared.SchellingNature;
        if (saved is null || saved.Closed || !saved.IsUsable()
            || saved.ActIndex - 1 != run.CurrentActIndex) return null;
        if (saved.IsRedesigned)
        {
            if (!FixedEntryScope.Active) return null;
            SchellingNature? rCanonical = TryGetCanonicalEvent();
            return rCanonical is null || run.VisitedEventIds.Contains(rCanonical.Id) ? null : rCanonical;
        }
        if (saved.RoutePlaced && !FixedEntryScope.Active) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !SchellingNatureFlow.IsRouteConsistent(saved, journey)) return null;
        SchellingNature? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        SchellingNatureState? saved = shared.SchellingNature;
        SchellingNature? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        // ENC-235: Redesigned Act 2 fixed Schelling after Spinoza Act 1 question turn (holding SpinozaGrindingFrame).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 1
            && shared.SpinozaCauseNetwork is { IsRedesignedHeraclitusAct1: true, Closed: true, OpensSchellingAct2: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<SpinozaGrindingFrame>()) is not null)
        {
            if (saved is { Closed: true }) return null;
            string act2Id = $"SCHELLING_NATURE:{run.Rng.Seed}:2";
            SchellingNatureState act2 = saved is { IsRedesignedAct2: true }
                ? saved
                : SchellingNatureState.CreateRedesignedAct2(act2Id);
            if (!act2.IsUsable()) return null;
            shared.SchellingNature = act2;
            Log.Info("[STS2Philosophers] Presenting redesigned Schelling Act 2 fixed.");
            return canonical;
        }

        // ENC-235: Redesigned Act 3 fixed Schelling after Spinoza Act 2 fixed (unless Leibniz turned to Hegel).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && shared.SpinozaCauseNetwork is { IsRedesignedHeraclitusAct2: true, Closed: true, OpensSchellingAct3: true }
            && shared.LeibnizMonadComparison is not { IsRedesigned: true, Closed: true, OpensHegelAct3: true }
            && run.Players[0].Relics.Any(r => r is LeibnizTwinPocketWatch or AnaximanderUnmarkedBeaker
                or HeraclitusLyre or SpinozaGrindingFrame))
        {
            if (saved is { Closed: true }) return null;
            string act3Id = $"SCHELLING_NATURE:{run.Rng.Seed}:3";
            SchellingNatureState act3 = saved is { IsRedesignedAct3: true }
                ? saved
                : SchellingNatureState.CreateRedesignedAct3(act3Id);
            if (!act3.IsUsable()) return null;
            shared.SchellingNature = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Schelling Act 3 fixed.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        // A first-act Spinoza turn skips his own room: the second act's fixed
        // slot is Schelling on 162, and Deleuze closes the line on 157.
        bool turnedSpinoza = run.CurrentActIndex == 1 && journey is not null
            && journey.CurrentNodeId == SchellingNatureState.SourceNodeId
            && journey.CompletedEdgeIds.Contains("WESTERN_EDGE_156");
        int routeAct = saved?.ActIndex ?? (turnedSpinoza ? 2 : journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "FRIEDRICH_WILHELM_JOSEPH_SCHELLING" ? 2
                : route.ActThreeFigure == "FRIEDRICH_WILHELM_JOSEPH_SCHELLING" ? 3 : 0)
            .DefaultIfEmpty(0).First());
        if (saved is not null && saved.ActIndex != routeAct) return null;
        // A route-placed Schelling room owns a fixed slot; only the act
        // boundary may open it. The legacy unplaced act-two room remains a
        // question for old saves.
        if (routeAct >= 2 && !FixedEntryScope.Active) return null;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == SchellingNatureState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? SchellingNatureState.CompletionEdgeId
            : SchellingNatureState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        SchellingNatureTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsChosen(run, journey, graph,
                    SchellingNatureState.CompletionEdgeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && SchellingNatureFlow.IsRouteConsistent(saved, journey),
            canonical is not null, routeAct);
        if (!SchellingNatureTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? SchellingNatureState.CreateAt($"SCHELLING_NATURE:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : SchellingNatureState.Create($"SCHELLING_NATURE:{run.Rng.Seed}:2"));
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !SchellingNatureFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.SchellingNature = candidate;
        Log.Info("[STS2Philosophers] Presenting Schelling's nature room.");
        return canonical;
    }

    private static SchellingNature? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<SchellingNature>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] SchellingNature is unavailable: {exception}");
            return null;
        }
    }
}
