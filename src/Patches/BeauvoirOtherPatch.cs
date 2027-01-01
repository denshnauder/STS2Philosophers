using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class BeauvoirOtherPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run))
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        BeauvoirOtherState? saved = shared.BeauvoirOther;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !BeauvoirOtherFlow.IsRouteConsistent(saved, journey)) return null;
        BeauvoirOther? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        bool fixedEntry = FixedEntryScope.Active;
        if ((!fixedEntry && !NativeQuestionNodeEvents.IsEntry(run)) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        BeauvoirOtherState? saved = shared.BeauvoirOther;
        BeauvoirOther? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-234: Redesigned Act 2 fixed Beauvoir after Act 1 ? Wollstonecraft.
        if (fixedEntry && run.CurrentActIndex == 1 && journey is not null
            && shared.WollstonecraftAdmission is { IsRedesigned: true, OpensBeauvoirAct2: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<WollstonecraftCoSeatPass>()) is not null)
        {
            var act2 = saved is { IsRedesigned: true, ActIndex: 2 }
                ? saved
                : BeauvoirOtherState.CreateRedesignedAct2($"BEAUVOIR_OTHER:{run.Rng.Seed}:2");
            if (!BeauvoirOtherFlow.IsRouteConsistent(act2, journey)) return null;
            shared.BeauvoirOther = act2;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Beauvoir after Act 1 ? Wollstonecraft.");
            return canonical;
        }

        // ENC-232 & ENC-241: Redesigned Act 3 fixed Beauvoir after Act 2 Merleau-Ponty (adopted or declined).
        if (fixedEntry && run.CurrentActIndex == 2 && journey is not null
            && (shared.MerleauPontyBody is { IsRedesigned: true, OpensBeauvoirAct3: true }
                || (journey.RouteId == "EMBODIED_PERCEPTION"
                    && shared.MerleauPontyBody is { ActIndex: 2, Closed: true, FixedDeclined: true }))
            && (run.Players[0].GetRelicById(ModelDb.GetId<MerleauPontyBlindCane>()) is not null
                || run.Players[0].GetRelicById(ModelDb.GetId<DescartesThinkingLens>()) is not null))
        {
            var redesigned = saved ?? BeauvoirOtherState.CreateRedesignedAct3($"BEAUVOIR_OTHER:{run.Rng.Seed}:3");
            if (!BeauvoirOtherFlow.IsRouteConsistent(redesigned, journey)) return null;
            shared.BeauvoirOther = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Beauvoir after Act 2 Merleau-Ponty.");
            return canonical;
        }

        // ENC-234 & ENC-236: Redesigned Act 3 fixed Beauvoir after Act 2 Wollstonecraft or Act 2 Sartre.
        if (fixedEntry && run.CurrentActIndex == 2 && journey is not null
            && (shared.WollstonecraftAdmission is { IsRedesigned: true, OpensBeauvoirAct3: true }
                    && (run.Players[0].GetRelicById(ModelDb.GetId<WollstonecraftCoSeatPass>()) is not null
                        || run.Players[0].GetRelicById(ModelDb.GetId<RousseauUncarvedStone>()) is not null)
                || shared.SartreExistence is { IsRedesigned: true, OpensBeauvoirAct3: true, Closed: true }
                    && (run.Players[0].GetRelicById(ModelDb.GetId<SartreUnsignedPass>()) is not null
                        || run.Players[0].GetRelicById(ModelDb.GetId<KierkegaardBridgeVoucher>()) is not null)))
        {
            var redesigned = saved ?? BeauvoirOtherState.CreateRedesignedAct3(
                $"BEAUVOIR_OTHER:{run.Rng.Seed}:3", fromWollstonecraftOrSartre: true);
            if (!BeauvoirOtherFlow.IsRouteConsistent(redesigned, journey)) return null;
            shared.BeauvoirOther = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 3 fixed Beauvoir.");
            return canonical;
        }
        if (fixedEntry)
        {
            int fixedAct = run.CurrentActIndex + 1;
            if (journey is null || fixedAct is not (2 or 3) || journey.LastFixedAct != fixedAct
                || journey.CurrentNodeId is not (BeauvoirOtherState.SourceNodeId
                    or BeauvoirOtherState.SartreSourceNodeId
                    or BeauvoirOtherState.MerleauSourceNodeId)) return null;
            WesternRouteGraph fixedGraph = WesternRouteGraph.LoadEmbedded();
            string fixedEdge = fixedGraph.GetEligibleEdges(journey, "Fixed")
                .Where(edge => edge.Act == fixedAct && edge.ToNodeId == BeauvoirOtherState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault() ?? string.Empty;
            if (fixedEdge.Length == 0) return null;
            var fixedCandidate = saved is { FixedMode: true } && saved.ActIndex == fixedAct ? saved : BeauvoirOtherState.CreateAt(
                $"BEAUVOIR_OTHER:{run.Rng.Seed}:{fixedAct}", fixedAct, fixedEdge, fixedMode: true);
            if (!fixedCandidate.EdgeCommitted && !fixedCandidate.FixedDeclined && !fixedCandidate.Closed)
            {
                fixedCandidate.ActIndex = fixedAct;
                fixedCandidate.EdgeId = fixedEdge;
                fixedCandidate.FixedMode = true;
            }
            if (!BeauvoirOtherFlow.IsRouteConsistent(fixedCandidate, journey)) return null;
            shared.BeauvoirOther = fixedCandidate;
            Log.Info("[STS2Philosophers] Presenting Beauvoir's other room on the fixed line.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        bool edgeEligible = journey is not null && WesternRouteGraph.LoadEmbedded()
            .GetEligibleEdges(journey, "Fixed")
            .Any(edge => edge.EdgeId == BeauvoirOtherState.CompletionEdgeId);
        BeauvoirOtherTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombatAfter(run,
                ModelDb.GetId<WollstonecraftAdmission>(), "WOLLSTONECRAFT_ADMISSION"),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(BeauvoirOtherState.RequiredEdgeId) == true, edgeEligible,
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && BeauvoirOtherFlow.IsRouteConsistent(saved, journey),
            canonical is not null);
        if (!BeauvoirOtherTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? BeauvoirOtherState.Create($"BEAUVOIR_OTHER:{run.Rng.Seed}:3");
        if (journey is null || !BeauvoirOtherFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.BeauvoirOther = candidate;
        Log.Info("[STS2Philosophers] Presenting Beauvoir's other-subject question.");
        return canonical;
    }

    private static BeauvoirOther? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<BeauvoirOther>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] BeauvoirOther is unavailable: {exception}");
            return null;
        }
    }
}
