using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class KantKnowledgeSynthesisPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        KantKnowledgeSynthesisState? saved = shared.KantKnowledgeSynthesis;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !KantKnowledgeSynthesisFlow.IsRouteConsistent(saved, journey)) return null;
        KantKnowledgeSynthesis? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        KantKnowledgeSynthesisState? saved = shared.KantKnowledgeSynthesis;
        KantKnowledgeSynthesis? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id) || journey is null) return null;

        if (saved is { Closed: true }) return null;

        // ENC-232: Redesigned Act 3 fixed Kant Knowledge Synthesis after Act 2 Hume Page B (holding HumeRouteLedger).
        if (FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && shared.HumeInduction is { IsRedesigned: true, OpensKantKnowledge: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<HumeRouteLedger>()) is not null)
        {
            var redesigned = saved ?? KantKnowledgeSynthesisState.CreateRedesigned($"KANT_KNOWLEDGE_SYNTHESIS:{run.Rng.Seed}:3");
            if (!KantKnowledgeSynthesisFlow.IsRouteConsistent(redesigned, journey)) return null;
            shared.KantKnowledgeSynthesis = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 Kant Knowledge Synthesis after Act 2 Hume.");
            return canonical;
        }

        if (saved is not null)
            return !saved.Closed && saved.IsUsable()
                && KantKnowledgeSynthesisFlow.IsRouteConsistent(saved, journey) ? canonical : null;

        bool edgeEligible = WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Fixed")
            .Any(edge => edge.EdgeId == KantKnowledgeSynthesisState.CompletionEdgeId);
        if (!edgeEligible) return null;

        var candidate = KantKnowledgeSynthesisState.Create($"KANT_KNOWLEDGE_SYNTHESIS:{run.Rng.Seed}:3");
        if (!KantKnowledgeSynthesisFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.KantKnowledgeSynthesis = candidate;
        Log.Info("[STS2Philosophers] Presenting Kant's synthesis of knowledge.");
        return canonical;
    }

    private static KantKnowledgeSynthesis? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<KantKnowledgeSynthesis>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] KantKnowledgeSynthesis is unavailable: {exception}");
            return null;
        }
    }
}
