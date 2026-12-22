using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class LutherSignedCarePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    // ENC-224: Act 2 '?' unified-pool entry after redesigned Augustine Page B (Wax) or Page C (Division Seal).
    internal static EventModel? TrySelectNative(RunState run)
    {
        if (FixedEntryScope.Active || !NativeQuestionNodeEvents.IsEntry(run) || run.CurrentActIndex != 1
            || run.Players.Count != 1
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            return null;
        if (shared.AugustinePromise is not { IsRedesigned: true, Closed: true, GrantsSuccessor: true } predecessor)
            return null;
        if (shared.LutherSignedCare is { Closed: true }) return null;
        var player = run.Players[0];
        bool holdsExpectedRelic = predecessor.GrantsWax
            ? player.GetRelicById(ModelDb.GetId<AugustinePromiseWax>()) is not null
            : player.GetRelicById(ModelDb.GetId<PlatoCivicSeal>()) is PlatoCivicSeal seal
              && seal.ResolveVariant() == PlatoCivicSealVariant.Division;
        if (!holdsExpectedRelic) return null;

        LutherSignedCare? canonical;
        try { canonical = ModelDb.Event<LutherSignedCare>(); }
        catch (Exception exception) { Log.Error($"[STS2Philosophers] Luther event unavailable: {exception}"); return null; }
        if (run.VisitedEventIds.Contains(canonical.Id)) return null;

        var candidate = shared.LutherSignedCare ?? LutherSignedCareState.CreateRedesigned(
            $"LUTHER_SIGNED_CARE:{run.Rng.Seed}:2", predecessor.InstanceId);
        if (!candidate.IsUsable() || shared.WesternJourney is null
            || !LutherSignedCareFlow.IsRouteConsistent(candidate, shared.WesternJourney, predecessor))
            return null;
        shared.LutherSignedCare = candidate;
        return canonical;
    }

    // Resume an allocated record at a real node; never create or reserve another instance.
    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        RunManager manager = RunManager.Instance;
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        var player = run.Players[0];
        var journey = shared.WesternJourney;
        var predecessor = shared.AugustinePromise;
        var saved = shared.LutherSignedCare;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        LutherSignedCare? canonical;
        try { canonical = ModelDb.Event<LutherSignedCare>(); }
        catch (Exception exception) { Log.Error($"[STS2Philosophers] Luther event unavailable: {exception}"); return null; }
        if (run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved.IsRedesigned)
        {
            if (FixedEntryScope.Active || run.CurrentActIndex != 1
                || journey is null || predecessor is null
                || !LutherSignedCareFlow.IsRouteConsistent(saved, journey, predecessor))
                return null;
            return canonical;
        }
        if (player.GetRelicById(ModelDb.GetId<PlatoCivicSeal>()) is not PlatoCivicSeal { CanOfferNativeQuestion: true } carrier
            || shared.CurrentDoctrine?.DoctrineId != carrier.Id.Entry) return null;
        var context = new LutherSignedCareTriggerContext(
            manager.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1, run.CurrentActIndex,
            NativeQuestionNodeEvents.IsEntry(run),
            NativeQuestionNodeEvents.CombatCount(shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex)),
            journey?.CurrentNodeId, journey?.LastFixedAct ?? 0, journey?.ResolvedQuestionActs.Contains(2) == true,
            player?.GetRelicById(ModelDb.GetId<PlatoCivicSeal>()) is PlatoCivicSeal { CanOfferLuther: true },
            predecessor is { EdgeCommitted: true, Closed: true },
            predecessor is not null && journey is not null && AugustinePromiseFlow.IsRouteConsistent(predecessor, journey),
            journey is not null && WesternRouteGraph.LoadEmbedded().GetEligibleEdges(journey, "Question")
                .Any(edge => edge.EdgeId == LutherSignedCareState.EdgeId),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && predecessor is not null
                && LutherSignedCareFlow.IsRouteConsistent(saved, journey, predecessor), canonical is not null);
        if (!LutherSignedCareTriggerPolicy.ShouldInsert(context)) return null;

        return canonical;
    }
}
