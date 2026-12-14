using System.Text.Json;

namespace STS2Philosophers;

internal static class HanFeiPublicStandardChecks
{
    public static void Run()
    {
        OnePageFlowHasTwoClosingChoices();
        LegacyOpenEventStatesStillRecoverAndClose();
        SaveRoundTripPreservesPendingAction();
        TriggerAllowsZeroCombatInActThreeAndRequiresInkLine();
        LocalizationCoversEveryPageAndOptionAndRelic();
        ZhuBiBuLogicCoversEnergyThirdCardReplayAndPenalties();
        Console.WriteLine("Han Fei public standard and Vermilion Ledger checks passed.");
    }

    private static void OnePageFlowHasTwoClosingChoices()
    {
        IReadOnlyList<HanFeiPublicStandardAction> initialOptions =
            HanFeiPublicStandardFlow.Options(HanFeiPublicStandardStage.Invitation);
        Assert(initialOptions.Count == 2
               && initialOptions[0] == HanFeiPublicStandardAction.EnforceByLaw
               && initialOptions[1] == HanFeiPublicStandardAction.WaiveShortfall,
            "Invitation must expose exactly EnforceByLaw and WaiveShortfall.");

        HanFeiPublicStandardState enforce = HanFeiPublicStandardState.Create("ENFORCE");
        Commit(enforce, HanFeiPublicStandardAction.EnforceByLaw);
        Assert(enforce is
               {
                   RouteDecision: HanFeiRouteDecision.HanFei,
                   Stage: HanFeiPublicStandardStage.ResultEnforceByLaw,
                   PracticeCompleted: true,
                   Closed: true,
               },
            "EnforceByLaw must immediately complete and close on the Han Fei endpoint.");
        Assert(!HanFeiPublicStandardFlow.TryPrepare(enforce, HanFeiPublicStandardAction.WaiveShortfall),
            "Closed Han Fei event must reject any further actions.");

        HanFeiPublicStandardState waive = HanFeiPublicStandardState.Create("WAIVE");
        Commit(waive, HanFeiPublicStandardAction.WaiveShortfall);
        Assert(waive is
               {
                   RouteDecision: HanFeiRouteDecision.Xunzi,
                   Stage: HanFeiPublicStandardStage.ResultWaiveShortfall,
                   PracticeCompleted: true,
                   Closed: true,
               },
            "WaiveShortfall must immediately complete and close while preserving the Xunzi route.");
    }

    private static void LegacyOpenEventStatesStillRecoverAndClose()
    {
        // Legacy in-flight pending action saved on Invitation before the one-page refactor.
        HanFeiPublicStandardState legacyInvitationPending = HanFeiPublicStandardState.Create("LEGACY_INV");
        legacyInvitationPending.PendingAction = HanFeiPublicStandardAction.TestPublicStandard;
        Assert(HanFeiPublicStandardFlow.TryCommitPending(legacyInvitationPending)
               && legacyInvitationPending.Stage == HanFeiPublicStandardStage.RuleDeclaration,
            "Legacy Invitation pending TestPublicStandard must still commit cleanly.");
        Commit(legacyInvitationPending, HanFeiPublicStandardAction.DeclareQuotaStandard);
        Commit(legacyInvitationPending, HanFeiPublicStandardAction.EnforceDeclaredStandard);
        Assert(legacyInvitationPending.Stage == HanFeiPublicStandardStage.ResultHanFeiQuota
               && !legacyInvitationPending.Closed
               && HanFeiPublicStandardFlow.TryClose(legacyInvitationPending)
               && legacyInvitationPending.Closed,
            "Legacy mid-event Han Fei save must still reach its result and close.");

        HanFeiPublicStandardState legacyXunziHearing = HanFeiPublicStandardState.Create("LEGACY_XUNZI");
        legacyXunziHearing.Stage = HanFeiPublicStandardStage.XunziHearing;
        Commit(legacyXunziHearing, HanFeiPublicStandardAction.KeepRoleBoundary);
        Assert(legacyXunziHearing.RouteDecision == HanFeiRouteDecision.Xunzi
               && legacyXunziHearing.Stage == HanFeiPublicStandardStage.ResultXunziRole
               && HanFeiPublicStandardFlow.TryClose(legacyXunziHearing)
               && legacyXunziHearing.Closed,
            "Legacy XunziHearing stage must still resolve and close.");
    }

    private static void SaveRoundTripPreservesPendingAction()
    {
        HanFeiPublicStandardState state = HanFeiPublicStandardState.Create("ROUND_TRIP");
        Assert(HanFeiPublicStandardFlow.TryPrepare(
                state,
                HanFeiPublicStandardAction.EnforceByLaw),
            "EnforceByLaw must be preparable before saving.");

        PhilosophyRunState restoredRun = PhilosophyRunStateCodec.Decode(
            PhilosophyRunStateCodec.Encode(new PhilosophyRunState
            {
                HanFeiPublicStandard = state,
            }));
        HanFeiPublicStandardState? restored = restoredRun.HanFeiPublicStandard;
        Assert(restored is
               {
                   Stage: HanFeiPublicStandardStage.Invitation,
                   PendingAction: HanFeiPublicStandardAction.EnforceByLaw,
               }
               && HanFeiPublicStandardFlow.TryCommitPending(restored)
               && restored.Stage == HanFeiPublicStandardStage.ResultEnforceByLaw
               && restored.Closed,
            "Save restore must resume exactly the prepared EnforceByLaw action once and close.");
    }

    private static void TriggerAllowsZeroCombatInActThreeAndRequiresInkLine()
    {
        Assert(LaterActRelicEligibilityCatalog.IsEligible(
                LaterActCandidateIds.HanFei,
                LaterActRelicEligibilityCatalog.ActThreeIndex,
                [RouteRelicIds.XunziShengMo]),
            "Ink Line must register Han Fei through the shared third-act eligibility catalog.");
        Assert(!LaterActRelicEligibilityCatalog.IsEligible(
                LaterActCandidateIds.HanFei,
                LaterActRelicEligibilityCatalog.ActThreeIndex,
                [RouteRelicIds.KongziMuduo]),
            "The replaced Muduo must not qualify for Han Fei.");

        HanFeiPublicStandardTriggerContext zeroCombatEligible = new(
            true, true, true, 2, 0, true,
            false, false, false, true);
        Assert(HanFeiPublicStandardTriggerPolicy.ShouldInsert(zeroCombatEligible),
            "Act three fixed entry must trigger Han Fei with zero combats when Ink Line is held.");
        Assert(!HanFeiPublicStandardTriggerPolicy.ShouldInsert(
                   zeroCombatEligible with { CurrentActIndex = 1 })
               && !HanFeiPublicStandardTriggerPolicy.ShouldInsert(
                   zeroCombatEligible with { HasRequiredRelic = false }),
            "A new instance must require act three and the current Ink Line relic.");
        Assert(HanFeiPublicStandardTriggerPolicy.ShouldInsert(zeroCombatEligible with
               {
                   HasRequiredRelic = false,
                   HasSavedInstance = true,
                   SavedInstanceUsable = true,
               })
               && !HanFeiPublicStandardTriggerPolicy.ShouldInsert(zeroCombatEligible with
               {
                   HasSavedInstance = true,
                   SavedInstanceUsable = true,
                   SavedInstanceClosed = true,
               }),
            "An open saved event may resume, but a closed event must never reopen.");
    }

    private static void LocalizationCoversEveryPageAndOptionAndRelic()
    {
        foreach (string language in new[] { "zhs", "eng" })
        {
            using JsonDocument eventsDoc = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "content",
                    "STS2Philosophers",
                    "localization",
                    language,
                    "events.json")));
            foreach (HanFeiPublicStandardStage stage in
                     Enum.GetValues<HanFeiPublicStandardStage>())
            {
                string page =
                    $"HAN_FEI_PUBLIC_STANDARD.pages.{HanFeiPublicStandardFlow.StageKey(stage)}";
                Assert(eventsDoc.RootElement.TryGetProperty($"{page}.description", out _),
                    $"Missing {language} page localization for {stage}.");
                foreach (HanFeiPublicStandardAction action in
                         HanFeiPublicStandardFlow.Options(stage))
                {
                    string option =
                        $"{page}.options.{HanFeiPublicStandardFlow.ActionKey(action)}";
                    Assert(eventsDoc.RootElement.TryGetProperty($"{option}.title", out _)
                           && eventsDoc.RootElement.TryGetProperty(
                               $"{option}.description",
                               out _),
                        $"Missing {language} option localization for {stage}/{action}.");
                }
            }

            using JsonDocument relicsDoc = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "content",
                    "STS2Philosophers",
                    "localization",
                    language,
                    "relics.json")));
            Assert(relicsDoc.RootElement.TryGetProperty("HAN_FEI_ZHU_BI_BU.title", out _)
                   && relicsDoc.RootElement.TryGetProperty("HAN_FEI_ZHU_BI_BU.description", out _)
                   && relicsDoc.RootElement.TryGetProperty("HAN_FEI_ZHU_BI_BU.flavor", out _),
                $"Missing {language} relic localization for HAN_FEI_ZHU_BI_BU.");
        }
    }

    private static void ZhuBiBuLogicCoversEnergyThirdCardReplayAndPenalties()
    {
        HanFeiZhuBiBuState state = new();
        state.BeginCombat();
        state.BeginTurn();

        // Turn-start energy claims exactly once per turn.
        Assert(state.TryClaimTurnStartEnergy() && !state.TryClaimTurnStartEnergy(),
            "Vermilion Ledger must grant start-of-turn Energy exactly once per turn.");

        // 1st and 2nd manual cards: no replay, no penalty.
        object play1 = new();
        Assert(!state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Attack, isManualPlay: true));
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play1) == 1);
        Assert(state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play1, currentBlock: 0).Kind
               == HanFeiZhuBiBuPenaltyKind.None);

        // Auto-play does not increment manual play count or trigger replay/penalty.
        object autoPlay = new();
        Assert(!state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Attack, isManualPlay: false));
        Assert(state.RecordManualCardPlay(isAutoPlay: true, isFirstInSeries: true, autoPlay) == 0);
        Assert(state.ManualCardsPlayedThisTurn == 1);

        object play2 = new();
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play2) == 2);
        Assert(state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play2, currentBlock: 0).Kind
               == HanFeiZhuBiBuPenaltyKind.None);

        // 3rd manual card: Attack or Skill replays; Power/Other does not; AutoPlay does not.
        Assert(state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Attack, isManualPlay: true)
               && state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Skill, isManualPlay: true)
               && !state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Other, isManualPlay: true)
               && !state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Attack, isManualPlay: false),
            "Only a manual 3rd Attack or Skill may gain an extra play.");
        Assert(state.TryMarkThirdCardReplayTriggered() && !state.TryMarkThirdCardReplayTriggered(),
            "Third-card replay lock must trigger once and prevent recursion.");
        Assert(!state.ShouldAddExtraPlayForNextManualCard(HanFeiZhuBiBuCardKind.Attack, isManualPlay: true),
            "Once locked, the 3rd-card replay must not recurse.");

        object play3First = new();
        object play3Replay = new();
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play3First) == 3);
        Assert(state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play3First, currentBlock: 0).Kind
               == HanFeiZhuBiBuPenaltyKind.None);
        // Replay copy (isFirstInSeries: false) must NOT count as manual card #4 or penalize!
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: false, play3Replay) == 0);
        Assert(state.ManualCardsPlayedThisTurn == 3);
        Assert(state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: false, play3Replay, currentBlock: 0).Kind
               == HanFeiZhuBiBuPenaltyKind.None,
            "The extra copy of the 3rd card must not count as the 4th manual card or apply penalty.");

        // 4th manual card with >= 4 Block -> lose 4 Block, 0 HP.
        object play4 = new();
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play4) == 4);
        HanFeiZhuBiBuPenalty p4 = state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play4, currentBlock: 6);
        Assert(p4 == new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.LoseBlock, 4),
            "With >= 4 Block, 4th manual card must lose 4 Block.");
        // Duplicate callback for same play4 must not double-penalize.
        Assert(state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play4, currentBlock: 2).Kind
               == HanFeiZhuBiBuPenaltyKind.None);

        // 5th manual card with 1..3 Block -> lose remaining Block (NOT HP!).
        object play5 = new();
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play5) == 5);
        HanFeiZhuBiBuPenalty p5 = state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play5, currentBlock: 2);
        Assert(p5 == new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.LoseBlock, 2),
            "With 1-3 Block, penalty must lose that Block and NOT lose HP.");

        // 6th manual card with 0 Block -> lose 1 HP.
        object play6 = new();
        Assert(state.RecordManualCardPlay(isAutoPlay: false, isFirstInSeries: true, play6) == 6);
        HanFeiZhuBiBuPenalty p6 = state.EvaluatePenaltyAfterCardPlayed(isAutoPlay: false, isFirstInSeries: true, play6, currentBlock: 0);
        Assert(p6 == new HanFeiZhuBiBuPenalty(HanFeiZhuBiBuPenaltyKind.LoseHp, 1),
            "With 0 Block, penalty must lose 1 HP.");

        // Next turn resets energy claim, replay lock, and manual card count.
        state.EndTurn();
        state.BeginTurn();
        Assert(state.ManualCardsPlayedThisTurn == 0
               && !state.HasGrantedEnergyThisTurn
               && !state.HasTriggeredThirdCardReplayThisTurn
               && state.TryClaimTurnStartEnergy(),
            "New turn must reset Vermilion Ledger energy, manual play count, and 3rd-card replay.");
    }

    private static void Commit(
        HanFeiPublicStandardState state,
        HanFeiPublicStandardAction action)
    {
        Assert(HanFeiPublicStandardFlow.TryPrepare(state, action),
            $"Action {action} should be legal from {state.Stage}.");
        Assert(HanFeiPublicStandardFlow.TryCommitPending(state),
            $"Action {action} should commit from {state.Stage}.");
    }

    private static void Assert(bool condition, string message = "HanFei assertion failed.")
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
