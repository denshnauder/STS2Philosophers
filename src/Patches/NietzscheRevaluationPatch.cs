using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class NietzscheRevaluationPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        NietzscheRevaluationState? saved = shared.NietzscheRevaluation;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !NietzscheRevaluationFlow.IsRouteConsistent(saved, journey)) return null;
        NietzscheRevaluation? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        NietzscheRevaluationState? saved = shared.NietzscheRevaluation;
        NietzscheRevaluation? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-236 & ENC-241: Redesigned Act 3 fixed Nietzsche after Act 2 Schopenhauer (adopted or declined).
        if (fixedEntry && run.CurrentActIndex == 2 && journey is not null
            && shared.SchopenhauerWillDenial is { IsRedesigned: true, Closed: true }
            && (run.Players[0].GetRelicById(ModelDb.GetId<SchopenhauerReturnReceipt>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<SocratesBalanceWeight>()) is not null))
        {
            var act3 = saved is { IsRedesigned: true, ActIndex: 3 }
                ? saved
                : NietzscheRevaluationState.CreateRedesignedAct3($"NIETZSCHE_REVALUATION:{run.Rng.Seed}:3");
            if (!NietzscheRevaluationFlow.IsRouteConsistent(act3, journey)) return null;
            shared.NietzscheRevaluation = act3;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Nietzsche after Schopenhauer.");
            return canonical;
        }

        // ENC-234: Redesigned Rousseau Iconoclast line (Act 1 ? and Act 2 fixed).
        RousseauUncarvedStone? stone = run.Players[0].GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) as RousseauUncarvedStone;
        if (stone is not null && stone.ResolveVariant() != RousseauStoneVariant.None && journey is { TurnedAct: 0 })
        {
            if (stone.ResolveVariant() != RousseauStoneVariant.Iconoclast || journey is null)
                return null;

            if (!fixedEntry && run.CurrentActIndex == 0)
            {
                var act1 = saved is { IsRedesigned: true, ActIndex: 1 }
                    ? saved
                    : NietzscheRevaluationState.CreateRedesignedAct1($"NIETZSCHE_REVALUATION:{run.Rng.Seed}:1");
                if (!NietzscheRevaluationFlow.IsRouteConsistent(act1, journey)) return null;
                shared.NietzscheRevaluation = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 ? Nietzsche.");
                return canonical;
            }

            if (fixedEntry && run.CurrentActIndex == 1)
            {
                var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                    ? saved
                    : NietzscheRevaluationState.CreateRedesignedAct2($"NIETZSCHE_REVALUATION:{run.Rng.Seed}:2");
                if (!NietzscheRevaluationFlow.IsRouteConsistent(act2, journey)) return null;
                shared.NietzscheRevaluation = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Nietzsche.");
                return canonical;
            }

            return null;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "FRIEDRICH_NIETZSCHE" ? 2
                : route.ActThreeFigure == "FRIEDRICH_NIETZSCHE" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == NietzscheRevaluationState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? NietzscheRevaluationState.CompletionEdgeId
            : NietzscheRevaluationState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        NietzscheRevaluationTriggerContext context = new(
            RunManager.Instance.IsInProgress, fixedEntry || NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsOnBranch(run, journey, graph, NietzscheRevaluationState.SourceNodeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && NietzscheRevaluationFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!NietzscheRevaluationTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? (routeAct >= 2
            ? NietzscheRevaluationState.CreateAt($"NIETZSCHE_REVALUATION:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : NietzscheRevaluationState.Create($"NIETZSCHE_REVALUATION:{run.Rng.Seed}:1"));
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = graph.GetEligibleEdges(journey!, "Fixed")
                    .Where(edge => edge.EdgeId == edgeId).Select(edge => edge.FromNodeId)
                    .FirstOrDefault() ?? string.Empty;
        }
        if (journey is null || !NietzscheRevaluationFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.NietzscheRevaluation = candidate;
        Log.Info("[STS2Philosophers] Presenting Nietzsche's revaluation room.");
        return canonical;
    }

    private static NietzscheRevaluation? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<NietzscheRevaluation>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] NietzscheRevaluation is unavailable: {exception}");
            return null;
        }
    }
}
