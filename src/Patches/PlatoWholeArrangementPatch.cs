using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class PlatoWholeArrangementPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectNative(RunState run)
    {
        RunManager manager = RunManager.Instance;

        if (!NativeQuestionNodeEvents.IsEntry(run)) return null;

        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? philosophy) || philosophy is null) return null;
        WesternJourneyState? journey = philosophy.WesternJourney;
        var player = run.Players.Count == 1 ? run.Players[0] : null;
        PlatoWholeArrangement? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        PlatoWholeArrangementState? saved = philosophy.PlatoWholeArrangement;
        if (saved is { Closed: true }) return null;

        // ENC-236: Redesigned Act 2 fixed Plato Common Duty after Protagoras v2 switch.
        if (FixedEntryScope.Active && run.CurrentActIndex == 1 && player is not null
            && philosophy.ProtagorasSharedDeliberation is { IsRedesigned: true, Closed: true, SwitchedToPlato: true }
            && player.GetRelicById(ModelDb.GetId<ProtagorasDualCounter>()) is not null)
        {
            var redesigned = saved is { IsRedesigned: true }
                ? saved
                : PlatoWholeArrangementState.CreateRedesigned($"PLATO_WHOLE_ARRANGEMENT:{run.Rng.Seed}:2");
            if (!redesigned.IsUsable()) return null;
            philosophy.PlatoWholeArrangement = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Plato Common Duty.");
            return canonical;
        }
        ActBehaviorState? behavior = philosophy.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        PlatoWholeArrangementTriggerContext context = new(
            manager.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains("WESTERN_EDGE_008") == true,
            journey?.DeclinedFixedActs.Contains(2) == true,
            journey?.CompletedEdgeIds.Contains(PlatoWholeArrangementState.CompletionEdgeId) == true,
            LaterActRelicEligibilityRuntime.IsEligible(
                player,
                LaterActCandidateIds.Plato,
                run.CurrentActIndex),
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            canonical is not null);
        if (!PlatoWholeArrangementTriggerPolicy.ShouldInsert(context))
        {
            return null;
        }

        // A scoped route can disallow the legacy edge even after 008.
        // Never start a new room whose completion the same graph will reject.
        if (saved is null && journey is not null
            && !WesternRouteGraph.LoadEmbedded().GetEligibleEdges(journey, "Fixed")
                .Any(edge => edge.EdgeId == PlatoWholeArrangementState.CompletionEdgeId))
            return null;

        var candidate = saved ?? PlatoWholeArrangementState.Create(
            $"PLATO_WHOLE_ARRANGEMENT:{run.Rng.Seed}:2");
        if (!candidate.IsUsable()) return null;
        philosophy.PlatoWholeArrangement = candidate;

        Log.Info("[STS2Philosophers] Presenting Plato's act-two whole arrangement.");
        return canonical;
    }

    private static PlatoWholeArrangement? TryGetCanonicalEvent()
    {
        try
        {
            return ModelDb.Event<PlatoWholeArrangement>();
        }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] PlatoWholeArrangement is unavailable: {exception}");
            return null;
        }
    }
}
