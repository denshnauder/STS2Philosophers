using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class PeirceInquiryPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        PeirceInquiryState? saved = shared.PeirceInquiry;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !PeirceInquiryFlow.IsRouteConsistent(saved, journey)) return null;
        PeirceInquiry? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        PeirceInquiryState? saved = shared.PeirceInquiry;
        PeirceInquiry? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;
        if (saved is { Closed: true }) return null;

        // ENC-236: Redesigned Act 2 fixed Peirce after Socrates Revise cup (unless Sextus switched to Descartes).
        if (FixedEntryScope.Active && run.CurrentActIndex == 1 && journey is { TurnedAct: 0 }
            && run.Players[0].GetRelicById(ModelDb.GetId<SocratesQuestionCup>()) is SocratesQuestionCup cup
            && cup.ResolveVariant() == SocratesCupVariant.Revise
            && shared.SextusOpposedAppearances is not { IsRedesigned: true, SwitchedToDescartes: true }
            && run.Players[0].GetRelicById(ModelDb.GetId<SextusSuspendedScale>()) is null)
        {
            var redesigned = saved is { IsRedesigned: true }
                ? saved
                : PeirceInquiryState.CreateRedesigned($"PEIRCE_INQUIRY:{run.Rng.Seed}:2");
            if (!PeirceInquiryFlow.IsRouteConsistent(redesigned, journey)) return null;
            shared.PeirceInquiry = redesigned;
            Log.Info("[STS2Philosophers] Presenting redesigned Act 2 fixed Peirce after Socrates Revise cup.");
            return canonical;
        }
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        int routeAct = journey is null ? 0 : WesternRouteTable.Instance.Routes
            .Where(route => route.RouteId == journey.RouteId)
            .Select(route => route.ActTwoFigure == "CHARLES_SANDERS_PEIRCE" ? 2
                : route.ActThreeFigure == "CHARLES_SANDERS_PEIRCE" ? 3 : 0)
            .DefaultIfEmpty(0).First();
        string routeSource = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == PeirceInquiryState.AdoptedNodeId)
                .Select(edge => edge.FromNodeId).FirstOrDefault() ?? string.Empty
            : string.Empty;
        string edgeId = routeAct >= 2
            ? graph.GetEligibleEdges(journey!, "Fixed")
                .Where(edge => edge.Act == routeAct && edge.ToNodeId == PeirceInquiryState.AdoptedNodeId)
                .Select(edge => edge.EdgeId).FirstOrDefault()
                ?? PeirceInquiryState.CompletionEdgeId
            : PeirceInquiryState.CompletionEdgeId;
        bool edgeEligible = journey is not null && graph.GetEligibleEdges(journey, "Fixed")
            .Any(edge => edge.EdgeId == edgeId);
        PeirceInquiryTriggerContext context = new(
            RunManager.Instance.IsInProgress, NativeQuestionNodeEvents.IsEntry(run), run.Players.Count == 1,
            run.CurrentActIndex, NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true),
            NativeQuestionNodeEvents.CombatCount(behavior), journey?.CurrentNodeId, journey?.LastFixedAct ?? 0,
            edgeEligible && journey is not null
                && (routeAct >= 2 || WesternFirstActBranch.IsChosen(run, journey, graph,
                    PeirceInquiryState.CompletionEdgeId)),
            saved is not null, saved?.IsUsable() == true, saved?.Closed == true,
            saved is not null && journey is not null && PeirceInquiryFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeSource);
        if (!PeirceInquiryTriggerPolicy.ShouldInsert(context)) return null;
        var candidate = saved ?? PeirceInquiryState.CreateAt(
            $"PEIRCE_INQUIRY:{run.Rng.Seed}:{routeAct}", routeAct, edgeId);
        if (saved is not null && !saved.EdgeCommitted && !saved.FixedDeclined && !saved.Closed)
        {
            candidate.ActIndex = routeAct;
            candidate.EdgeId = edgeId;
        }
        candidate.RouteSourceNodeId = routeSource;
        if (journey is null || !PeirceInquiryFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.PeirceInquiry = candidate;
        Log.Info("[STS2Philosophers] Presenting Mill's harm question.");
        return canonical;
    }

    private static PeirceInquiry? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<PeirceInquiry>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] PeirceInquiry is unavailable: {exception}");
            return null;
        }
    }
}
