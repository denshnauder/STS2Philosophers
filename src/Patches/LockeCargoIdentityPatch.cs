using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class LockeCargoIdentityPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        LockeCargoIdentityState? saved = shared.LockeCargoIdentity;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !LockeCargoIdentityFlow.IsRouteConsistent(saved, journey)) return null;
        LockeCargoIdentity? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        LockeCargoIdentityState? saved = shared.LockeCargoIdentity;
        LockeCargoIdentity? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        bool hasEmpiricalLens = run.Players[0].Relics.OfType<DescartesThinkingLens>()
            .Any(relic => relic.ResolveVariant() == DescartesLensVariant.Empirical);

        // ENC-232 Act 1 ? (early Locke) and Act 2 fixed Locke on Descartes Empirical branch.
        if (hasEmpiricalLens && journey is { TurnedAct: 0 })
        {
            if (!FixedEntryScope.Active && run.CurrentActIndex == 0)
            {
                var act1 = saved ?? LockeCargoIdentityState.CreateRedesignedAt(
                    $"LOCKE_CARGO_IDENTITY:{run.Rng.Seed}:1", 1);
                if (!LockeCargoIdentityFlow.IsRouteConsistent(act1, journey)) return null;
                shared.LockeCargoIdentity = act1;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 1 question Locke.");
                return canonical;
            }
            if (FixedEntryScope.Active && run.CurrentActIndex == 1)
            {
                var act2 = saved ?? LockeCargoIdentityState.CreateRedesignedAt(
                    $"LOCKE_CARGO_IDENTITY:{run.Rng.Seed}:2", 2);
                if (!LockeCargoIdentityFlow.IsRouteConsistent(act2, journey)) return null;
                shared.LockeCargoIdentity = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Locke.");
                return canonical;
            }
            return null;
        }

        if (!run.Players[0].Relics.OfType<DescartesThinkingLens>()
            .Any(relic => relic.CanOfferNativeQuestion)) return null;

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Question")
            .Any(edge => edge.EdgeId == LockeCargoIdentityState.EdgeId
                || edge.EdgeId == LockeCargoIdentityState.SecondActEdgeId);
        LockeCargoIdentityTriggerContext context = new(
            RunManager.Instance.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.HasCompletedCombat(run),
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            edgeEligible,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            saved is not null && journey is not null && LockeCargoIdentityFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            journey?.RouteId == "EXPERIENCE_AND_SELF");
        if (!LockeCargoIdentityTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved ?? LockeCargoIdentityState.CreateAt($"LOCKE_CARGO_IDENTITY:{run.Rng.Seed}:{run.CurrentActIndex + 1}", run.CurrentActIndex + 1);
        // A fresh Locke record must not carry the nested Berkeley sub-record: the
        // result screen would offer it as an INSPECT_SCREEN entry that bypasses the
        // real question node. Only new records are cleared; a saved record keeps
        // whatever sub-record it already holds.
        if (saved is null) candidate.Berkeley = null;
        if (journey is null || !LockeCargoIdentityFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.LockeCargoIdentity = candidate;

        Log.Info("[STS2Philosophers] Presenting Locke's cargo-identity question.");
        return canonical;
    }

    private static LockeCargoIdentity? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<LockeCargoIdentity>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] LockeCargoIdentity is unavailable: {exception}");
            return null;
        }
    }
}
