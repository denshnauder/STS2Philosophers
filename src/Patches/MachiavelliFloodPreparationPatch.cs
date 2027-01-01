using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;
internal static class MachiavelliFloodPreparationPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        MachiavelliFloodPreparationState? saved = shared.MachiavelliFloodPreparation;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !MachiavelliFloodPreparationFlow.IsRouteConsistent(saved, journey)) return null;
        MachiavelliFloodPreparation? canonical;
        try { canonical = ModelDb.Event<MachiavelliFloodPreparation>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] Machiavelli event unavailable while resuming: {exception}");
            return null;
        }
        return run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        RunManager manager = RunManager.Instance;
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        var journey = shared.WesternJourney;
        // At an act boundary the slot belongs to the figure the line names for that
        // act. Rousseau's unrestricted act-two edge to Machiavelli otherwise takes
        // the education line's slot from Wollstonecraft.
        if (FixedEntryScope.Active && journey is not null)
        {
            string? namedFigure = WesternRouteTable.Instance.Routes
                .Where(route => route.RouteId == journey.RouteId)
                .Select(route => run.CurrentActIndex == 1 ? route.ActTwoFigure
                    : run.CurrentActIndex == 2 ? route.ActThreeFigure : null)
                .DefaultIfEmpty(null).First();
            if (!string.IsNullOrEmpty(namedFigure) && namedFigure != "NICCOLO_MACHIAVELLI") return null;
        }
        var saved = shared.MachiavelliFloodPreparation;
        MachiavelliFloodPreparation? canonical;
        try { canonical = ModelDb.Event<MachiavelliFloodPreparation>(); }
        catch (Exception e) { Log.Error($"[STS2Philosophers] Machiavelli event unavailable: {e}"); return null; }
        if (run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;
        var player = run.Players.Count == 1 ? run.Players[0] : null;

        // ENC-234: Redesigned Rousseau Preparedness line (Act 2 fixed).
        if (player?.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) is RousseauUncarvedStone stone
            && stone.ResolveVariant() != RousseauStoneVariant.None
            && journey is { TurnedAct: 0 })
        {
            if (stone.ResolveVariant() != RousseauStoneVariant.Preparedness
                || !FixedEntryScope.Active || run.CurrentActIndex != 1 || journey is null)
                return null;
            var act2 = saved is { IsRedesigned: true }
                ? saved
                : MachiavelliFloodPreparationState.CreateRedesignedAct2($"MACHIAVELLI_FLOOD_PREPARATION:{run.Rng.Seed}:2");
            if (!MachiavelliFloodPreparationFlow.IsRouteConsistent(act2, journey)) return null;
            shared.MachiavelliFloodPreparation = act2;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Machiavelli.");
            return canonical;
        }
        var context = new MachiavelliFloodPreparationTriggerContext(
            manager.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1, run.CurrentActIndex,
            NativeQuestionNodeEvents.HasCompletedCombat(run),
            NativeQuestionNodeEvents.CombatCount(shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex)),
            journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            journey is not null && WesternRouteGraph.LoadEmbedded().GetEligibleEdges(journey, "Fixed")
                .Any(edge => edge.EdgeId == MachiavelliFloodPreparationState.CompletionEdgeId),
            player?.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) is RousseauUncarvedStone { CanOfferMachiavelli: true }
                && LaterActRelicEligibilityRuntime.IsEligible(player, LaterActCandidateIds.Machiavelli, run.CurrentActIndex),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && MachiavelliFloodPreparationFlow.IsRouteConsistent(saved, journey),
            canonical is not null);
        if (!MachiavelliFloodPreparationTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? MachiavelliFloodPreparationState.Create(
            $"MACHIAVELLI_FLOOD_PREPARATION:{run.Rng.Seed}:2");
        if (journey is null || !MachiavelliFloodPreparationFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.MachiavelliFloodPreparation = candidate;
        return canonical;
    }
}
