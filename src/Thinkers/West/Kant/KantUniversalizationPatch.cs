using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class KantUniversalizationPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        KantUniversalizationState? saved = shared.KantUniversalization;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        if (journey is null || !KantUniversalizationFlow.IsRouteConsistent(saved, journey)) return null;
        KantUniversalization? canonical = TryGetCanonicalEvent();
        return canonical is null || run.VisitedEventIds.Contains(canonical.Id) ? null : canonical;
    }

    internal static EventModel? TrySelectNative(RunState run)
    {
        if (!NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;

        WesternJourneyState? journey = shared.WesternJourney;
        KantUniversalizationState? saved = shared.KantUniversalization;
        KantUniversalization? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        // The route's own handover into Kant names the act this room stands in;
        // the legacy path keeps the room on its own edge.
        // The handover only places the room when it fills the slot this boundary
        // is opening; an earlier or later act's edge is just visible, not this
        // room's.
        // ENC-229: Three redesigned fixed entries (Act 2 GateRule, Act 3 GateRule, Act 3 GranaryIou).
        if (FixedEntryScope.Active && journey is not null)
        {
            var player = run.Players[0];
            // 1) Act 2 fixed: Act 1 early Montesquieu (Interlock) + holding MontesquieuThreeCabinetCharter (Interlock).
            bool act2FromEarlyMontesquieu = run.CurrentActIndex == 1
                && shared.MontesquieuBalance is { IsEarlyQuestion: true, Closed: true, EdgeCommitted: true }
                && player.GetRelicById(ModelDb.GetId<MontesquieuThreeCabinetCharter>()) is MontesquieuThreeCabinetCharter earlyCharter
                && earlyCharter.ResolveVariant() == MontesquieuCharterVariant.Interlock;
            if (act2FromEarlyMontesquieu)
            {
                if (saved is { Closed: true }) return null;
                var candidateAct2 = saved ?? KantUniversalizationState.CreateRedesigned(
                    $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:2", KantRedesignedEntryKind.Act2GateRule);
                if (!KantUniversalizationFlow.IsRouteConsistent(candidateAct2, journey)) return null;
                shared.KantUniversalization = candidateAct2;
                Log.Info("[STS2Philosophers] Presenting redesigned Kant Act 2 Gate Rule after early Montesquieu Interlock.");
                return canonical;
            }

            // 2) Act 3 fixed Granary IOU: Luther Page B + holding LutherCrossedSignature.
            bool act3FromLuther = run.CurrentActIndex == 2
                && shared.LutherSignedCare is { IsRedesigned: true, Closed: true, SwitchedToKant: true }
                && player.GetRelicById(ModelDb.GetId<LutherCrossedSignature>()) is not null;
            if (act3FromLuther)
            {
                if (saved is { Closed: true }) return null;
                var candidateGranary = saved ?? KantUniversalizationState.CreateRedesigned(
                    $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:3", KantRedesignedEntryKind.Act3GranaryIou);
                if (!KantUniversalizationFlow.IsRouteConsistent(candidateGranary, journey)) return null;
                shared.KantUniversalization = candidateGranary;
                Log.Info("[STS2Philosophers] Presenting redesigned Kant Act 3 Granary IOU after Luther Crossed Signature.");
                return canonical;
            }

            // 3) Act 3 fixed Gate Rule: Act 2 Montesquieu adopted (with or without Voltaire return)
            //    + holding MontesquieuThreeCabinetCharter (either variant) or VoltaireBannedPamphlet.
            bool act3FromMontesquieuOrVoltaire = run.CurrentActIndex == 2
                && shared.MontesquieuBalance is { IsEarlyQuestion: false, Closed: true, EdgeCommitted: true }
                && (player.GetRelicById(ModelDb.GetId<MontesquieuThreeCabinetCharter>()) is not null
                    || player.GetRelicById(ModelDb.GetId<VoltaireBannedPamphlet>()) is not null);
            if (act3FromMontesquieuOrVoltaire)
            {
                if (saved is { Closed: true }) return null;
                var candidateAct3 = saved ?? KantUniversalizationState.CreateRedesigned(
                    $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:3", KantRedesignedEntryKind.Act3GateRule);
                if (!KantUniversalizationFlow.IsRouteConsistent(candidateAct3, journey)) return null;
                shared.KantUniversalization = candidateAct3;
                Log.Info("[STS2Philosophers] Presenting redesigned Kant Act 3 Gate Rule after Act 2 Montesquieu/Voltaire.");
                return canonical;
            }
        }

        // Checks and Justice (分职) return-to-Kant branch:
        // If the player declined Montesquieu (Act 1 or Act 2), then declined/left Aristotle
        // civic inquiry in Act 2 while retaining the Division Civic Seal, Act 3 fixed hands
        // back to Kant without altering any other Kant entry.
        bool returnToKantAfterAristotleDecline = FixedEntryScope.Active
            && run.CurrentActIndex == 2
            && journey is { RouteRules: true, RouteId: "CHECKS_AND_JUSTICE", CurrentNodeId: AristotleCivicInquiryState.RequiredNodeId }
            && shared.MontesquieuBalance is { Closed: true, FixedDeclined: true } declinedMontesquieu
            && declinedMontesquieu.IsUsable()
            && !declinedMontesquieu.EdgeCommitted
            && shared.AristotleCivicInquiry is { Closed: true, IsRedesigned: false } declinedAristotle
            && declinedAristotle.IsUsable()
            && !declinedAristotle.ConfirmedActions.Contains(AristotleCivicInquiryAction.AdoptInquiry)
            && run.Players[0].GetRelicById(ModelDb.GetId<PlatoCivicSeal>()) is PlatoCivicSeal divisionSeal
            && divisionSeal.ResolveVariant() == PlatoCivicSealVariant.Division;
        if (returnToKantAfterAristotleDecline)
        {
            var returnCandidate = saved ?? KantUniversalizationState.CreateAt(
                $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:3", 3, "WESTERN_EDGE_115");
            returnCandidate.RoutePlaced = true;
            if (returnCandidate.RouteSourceNodeId.Length == 0)
                returnCandidate.RouteSourceNodeId = AristotleCivicInquiryState.RequiredNodeId;
            if (journey is null || !KantUniversalizationFlow.IsRouteConsistent(returnCandidate, journey)) return null;
            shared.KantUniversalization = returnCandidate;
            Log.Info("[STS2Philosophers] Presenting Kant's universalization after declining Montesquieu and Aristotle.");
            return canonical;
        }

        WesternGraphEdge? handover = journey is null ? null : graph.GetEligibleEdges(journey, "Fixed")
            .FirstOrDefault(edge => edge.ToNodeId == KantUniversalizationState.AdoptedNodeId
                && edge.Act is 2 or 3 && edge.Act == journey.LastFixedAct);
        int routeAct = handover?.Act ?? 0;
        string edgeId = handover?.EdgeId ?? KantUniversalizationState.CompletionEdgeId;
        bool edgeEligible = journey is not null
            && graph.GetEligibleEdges(journey, "Fixed").Any(edge => edge.EdgeId == edgeId);
        KantUniversalizationTriggerContext context = new(
            RunManager.Instance.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            // A route-placed room follows the act's own fight; the legacy path
            // keeps the fight it has always asked for.
            routeAct >= 2
                ? NativeQuestionNodeEvents.HasCompletedCombat(run, normalOnly: true)
                : NativeQuestionNodeEvents.HasCompletedCombatAfterAcrossActs(run,
                    ModelDb.GetId<RousseauConsent>(), "ROUSSEAU_CONSENT"),
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey?.CompletedEdgeIds.Contains(KantUniversalizationState.RequiredEdgeId) == true,
            edgeEligible,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            saved is not null && journey is not null && KantUniversalizationFlow.IsRouteConsistent(saved, journey),
            canonical is not null,
            routeAct);
        if (!KantUniversalizationTriggerPolicy.ShouldInsert(context)) return null;

        var candidate = saved ?? (routeAct >= 2
            ? KantUniversalizationState.CreateAt($"KANT_UNIVERSALIZATION:{run.Rng.Seed}:{routeAct}", routeAct, edgeId)
            : KantUniversalizationState.Create($"KANT_UNIVERSALIZATION:{run.Rng.Seed}:3"));
        if (routeAct >= 2)
        {
            candidate.RoutePlaced = true;
            if (candidate.RouteSourceNodeId.Length == 0)
                candidate.RouteSourceNodeId = handover!.FromNodeId;
        }
        if (journey is null || !KantUniversalizationFlow.IsRouteConsistent(candidate, journey)) return null;
        shared.KantUniversalization = candidate;

        Log.Info("[STS2Philosophers] Presenting Kant's universalization question.");
        return canonical;
    }

    private static KantUniversalization? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<KantUniversalization>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] KantUniversalization is unavailable: {exception}");
            return null;
        }
    }
}
