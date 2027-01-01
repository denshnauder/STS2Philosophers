using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class HumeInductionPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        HumeInductionState? saved = shared.HumeInduction;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !HumeInductionFlow.IsRouteConsistent(saved, journey)) return null;
        HumeInduction? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        HumeInductionState? saved = shared.HumeInduction;
        HumeInduction? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 2 fixed Hume (after Act 1 ? Locke) and Act 3 fixed Hume (after Act 2 Locke / Berkeley).
        if (FixedEntryScope.Active && journey is not null)
        {
            if (run.CurrentActIndex == 1
                && shared.LockeCargoIdentity is { IsRedesigned: true, ActIndex: 1, Closed: true, EdgeCommitted: true }
                && run.Players[0].GetRelicById(ModelDb.GetId<LockeCargoLedger>()) is not null)
            {
                var act2 = saved ?? HumeInductionState.CreateRedesignedAt($"HUME_INDUCTION:{run.Rng.Seed}:2", 2);
                if (!HumeInductionFlow.IsRouteConsistent(act2, journey)) return null;
                shared.HumeInduction = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Hume after Act 1 Locke.");
                return canonical;
            }
            if (run.CurrentActIndex == 2
                && (shared.LockeCargoIdentity is { IsRedesigned: true, ActIndex: 2, Closed: true, EdgeCommitted: true }
                    && (run.Players[0].GetRelicById(ModelDb.GetId<LockeCargoLedger>()) is not null
                        || run.Players[0].GetRelicById(ModelDb.GetId<BerkeleySecondObserverSeal>()) is not null)
                    || shared.DescartesMethodicReconstruction is { IsRedesigned: true, Closed: true, AdoptedReconstruction: true }
                        && run.Players[0].GetRelicById(ModelDb.GetId<DescartesThinkingLens>()) is DescartesThinkingLens lens
                        && lens.ResolveVariant() == DescartesLensVariant.Empirical))
            {
                var act3 = saved ?? HumeInductionState.CreateRedesignedAt($"HUME_INDUCTION:{run.Rng.Seed}:3", 3);
                if (!HumeInductionFlow.IsRouteConsistent(act3, journey)) return null;
                shared.HumeInduction = act3;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Hume.");
                return canonical;
            }
        }

        if (!run.Players[0].Relics.OfType<DescartesThinkingLens>()
            .Any(relic => relic.CanOfferNativeQuestion)) return null;
        // Continue a published run whose journey predates route-name fields.
        if (FixedEntryScope.Active && run.CurrentActIndex == 2 && journey is not null
            && !journey.RouteRules && journey.CompletedEdgeIds.Contains(LockeCargoIdentityState.SecondActEdgeId))
        {
            journey.EntryNodeId = LockeCargoIdentityState.SourceNodeId;
            journey.RouteId = "EXPERIENCE_AND_SELF";
            journey.RouteRules = true;
        }

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        // A route may name Hume as its third act; the handover into him is then
        // that route's own act-three edge, not the default second-act one.
        string routeEdgeId = journey is null ? string.Empty
            : WesternRouteTable.Instance.Routes
                .Where(route => route.RouteId == journey.RouteId && route.ActThreeFigure == "DAVID_HUME")
                .Select(_ => graph.GetEligibleEdges(journey, "Fixed")
                    .Where(edge => edge.Act == 3 && edge.ToNodeId == HumeInductionState.AdoptedNodeId)
                    .Select(edge => edge.EdgeId).FirstOrDefault() ?? string.Empty)
                .DefaultIfEmpty(string.Empty).First();
        bool edgeEligible = journey is not null && graph.GetEligibleEdges(journey, "Fixed")
            .Any(edge => edge.EdgeId == HumeInductionState.CompletionEdgeId
                || edge.EdgeId == HumeInductionState.SecondActEdgeId
                || routeEdgeId.Length > 0 && edge.EdgeId == routeEdgeId);
        HumeInductionTriggerContext context = new(
            RunManager.Instance.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.HasCompletedCombatAfterAcrossActs(run,
                ModelDb.GetId<LockeCargoIdentity>(), "LOCKE_CARGO_IDENTITY"),
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey is not null
                && (journey.CompletedEdgeIds.Contains(HumeInductionState.RequiredEdgeId)
                    || journey.CompletedEdgeIds.Contains(HumeInductionState.SecondActEdgeId)
                    || journey.CompletedEdgeIds.Contains(LockeCargoIdentityState.SecondActEdgeId)),
            edgeEligible,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            saved is not null && journey is not null && HumeInductionFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            journey?.RouteId == "EXPERIENCE_AND_SELF");
        if (!HumeInductionTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved ?? HumeInductionState.CreateAt(
            $"HUME_INDUCTION:{run.Rng.Seed}:{run.CurrentActIndex + 1}", run.CurrentActIndex + 1);
        if (journey is null || !HumeInductionFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.HumeInduction = candidate;

        Log.Info("[STS2Philosophers] Presenting Hume's induction question.");
        return canonical;
    }

    private static HumeInduction? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<HumeInduction>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] HumeInduction is unavailable: {exception}");
            return null;
        }
    }
}
