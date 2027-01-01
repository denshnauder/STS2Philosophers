using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class WittgensteinGamePatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WittgensteinGameState? saved = shared.WittgensteinGame;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !WittgensteinGameFlow.IsRouteConsistent(saved, journey)) return null;
        WittgensteinGame? canonical = TryGetCanonicalEvent();
        if (canonical is null) return null;
        // Allow resuming Act 3 Wittgenstein even if Act 2 Early Wittgenstein already marked canonical visited.
        if (saved.ActIndex < 3 && run.VisitedEventIds.Contains(canonical.Id)) return null;
        return canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        WittgensteinGameState? saved = shared.WittgensteinGame;
        WittgensteinGame? canonical = TryGetCanonicalEvent();
        if (canonical is null) return null;

        // ENC-233: Redesigned Act 2 Early Wittgenstein (Diagram branch) and Act 3 Wittgenstein (2 distinct openings).
        var player = run.Players[0];
        bool hasDiagramTablet = player.Relics.OfType<AristotleCategoryTablet>()
            .Any(relic => relic.ResolveVariant() == AristotleTabletVariant.Diagram);
        bool hasRuleCard = player.GetRelicById(ModelDb.GetId<WittgensteinGameRuleCard>()) is not null;
        bool hasTranslationTable = player.GetRelicById(ModelDb.GetId<CarnapTranslationTable>()) is not null;
        bool hasRussellBadge = player.GetRelicById(ModelDb.GetId<RussellDefiniteBadge>()) is not null;

        bool unturnedDiagram = hasDiagramTablet && journey is { TurnedAct: 0 };
        bool act3AfterDeclinedEarly = fixedEntry && run.CurrentActIndex == 2
            && journey is { RouteId: "ORDINARY_SPEECH" }
            && saved is { FixedMode: true, ActIndex: 2, Closed: true, FixedDeclined: true }
            && player.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>()) is not null;

        if (journey is not null && (unturnedDiagram || act3AfterDeclinedEarly || hasRuleCard || hasTranslationTable
            || hasRussellBadge || saved is { IsRedesigned: true }))
        {
            if (!fixedEntry) return null;

            // Act 2 fixed: Early Wittgenstein (from Aristotle Diagram branch)
            if (run.CurrentActIndex == 1 && unturnedDiagram)
            {
                if (saved is { Closed: true } || run.VisitedEventIds.Contains(canonical.Id)) return null;
                var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                    ? saved
                    : WittgensteinGameState.CreateRedesignedAct2Early($"WITTGENSTEIN_GAME:{run.Rng.Seed}:2");
                if (!WittgensteinGameFlow.IsRouteConsistent(act2, journey)) return null;
                shared.WittgensteinGame = act2;
                Log.Info("[STS2Philosophers] Presenting redesigned Act 2 Early Wittgenstein.");
                return canonical;
            }

            // Act 3 fixed: Late Wittgenstein (from Act 2 Early Wittgenstein) OR Picture & Expression (from Act 2 Russell)
            if (run.CurrentActIndex == 2)
            {
                // No duplicate in Act 3!
                if (saved is { IsRedesigned: true, ActIndex: 3, Closed: true }) return null;

                if (saved is { IsRedesigned: true, ActIndex: 3, Closed: false })
                {
                    if (!WittgensteinGameFlow.IsRouteConsistent(saved, journey)) return null;
                    return canonical;
                }

                // Opening 1: Late Wittgenstein (Language Games) after Act 2 Early Wittgenstein (adopted or kept original)
                if ((saved is { IsRedesigned: true, ActIndex: 2, Closed: true }
                        && (hasRuleCard || hasTranslationTable || hasDiagramTablet))
                    || act3AfterDeclinedEarly)
                {
                    var act3Late = WittgensteinGameState.CreateRedesignedAct3Late($"WITTGENSTEIN_GAME:{run.Rng.Seed}:3");
                    if (!WittgensteinGameFlow.IsRouteConsistent(act3Late, journey)) return null;
                    shared.WittgensteinGame = act3Late;
                    Log.Info("[STS2Philosophers] Presenting redesigned Act 3 Late Wittgenstein.");
                    return canonical;
                }

                // Opening 2: Picture & Expression after Act 2 Russell adoption (either badge variant)
                if (saved is null
                    && shared.RussellAnalysis is { IsRedesigned: true, ActIndex: 2, Closed: true, Adopted: true }
                    && hasRussellBadge)
                {
                    var act3Russell = WittgensteinGameState.CreateRedesignedAct3Russell($"WITTGENSTEIN_GAME:{run.Rng.Seed}:3");
                    if (!WittgensteinGameFlow.IsRouteConsistent(act3Russell, journey)) return null;
                    shared.WittgensteinGame = act3Russell;
                    Log.Info("[STS2Philosophers] Presenting redesigned Act 3 Wittgenstein (Russell opening).");
                    return canonical;
                }
            }
            return null;
        }

        // Legacy path preserved below
        bool lateFixedPhase = fixedEntry && run.CurrentActIndex == 2;
        if (!lateFixedPhase && run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (fixedEntry)
        {
            if (journey is null || run.CurrentActIndex is not (1 or 2)) return null;
            int fixedAct = run.CurrentActIndex + 1;
            WesternRouteGraph fixedGraph = WesternRouteGraph.LoadEmbedded();
            string fixedEdge;
            string fixedSource;
            if (fixedAct == 2)
            {
                fixedEdge = WittgensteinGameState.EarlyCompletionEdgeId;
                fixedSource = WittgensteinGameState.EarlySourceNodeId;
                if (!fixedGraph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == fixedEdge)) return null;
            }
            else
            {
                WesternGraphEdge? lateEdge = fixedGraph.GetEligibleEdges(journey, "Fixed")
                    .FirstOrDefault(edge => edge.Act == 3
                        && edge.ToNodeId == WittgensteinGameState.AdoptedNodeId);
                fixedEdge = lateEdge?.EdgeId ?? string.Empty;
                fixedSource = lateEdge?.FromNodeId
                    ?? (journey.RouteId == "ORDINARY_SPEECH"
                        && journey.CompletedEdgeIds.Contains(WittgensteinGameState.EarlyCompletionEdgeId)
                        ? WittgensteinGameState.AdoptedNodeId : string.Empty);
                if (fixedSource.Length == 0) return null;
            }
            if (journey.CurrentNodeId != fixedSource || journey.LastFixedAct != fixedAct) return null;
            if (fixedAct == 2 && run.VisitedEventIds.Contains(canonical.Id)) return null;
            if (fixedAct == 3 && saved is { Closed: true, FixedMode: true, ActIndex: 2 })
                saved = null;
            if (saved is { Closed: true } || saved is not null && !saved.IsUsable()) return null;
            var fixedCandidate = saved is { FixedMode: true } && saved.ActIndex == fixedAct && saved.EdgeId == fixedEdge
                ? saved
                : WittgensteinGameState.CreateAt(
                    $"WITTGENSTEIN_GAME:{run.Rng.Seed}:{fixedAct}", fixedAct, fixedEdge, fixedMode: true);
            fixedCandidate.FixedSourceNodeId = fixedSource;
            if (!WittgensteinGameFlow.IsRouteConsistent(fixedCandidate, journey)) return null;
            shared.WittgensteinGame = fixedCandidate;
            Log.Info(fixedAct == 2
                ? "[STS2Philosophers] Presenting the early Wittgenstein room on the fixed line."
                : "[STS2Philosophers] Presenting the late Wittgenstein room on the fixed line.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Question")
            .Any(edge => edge.EdgeId == WittgensteinGameState.CompletionEdgeId);
        WittgensteinGameTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(WittgensteinGameState.RequiredEdgeId) == true, edgeEligible,
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && WittgensteinGameFlow.IsRouteConsistent(saved, journey),
            canonical is not null);
        if (!WittgensteinGameTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? WittgensteinGameState.Create($"WITTGENSTEIN_GAME:{run.Rng.Seed}:3");
        if (journey is null || !WittgensteinGameFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.WittgensteinGame = candidate;
        Log.Info("[STS2Philosophers] Presenting Wittgenstein's language-game question.");
        return canonical;
    }

    private static WittgensteinGame? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<WittgensteinGame>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] WittgensteinGame is unavailable: {exception}");
            return null;
        }
    }
}
