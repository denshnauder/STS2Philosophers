using System.Text.Json;
using System.Text.Json.Nodes;
using STS2Philosophers;

internal static class MarcusAureliusCampPracticeChecks
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        PhilosophyRunState before = EpictetusGuidePracticeChecks.Fixture();
        Check(before.MarcusAureliusCampPractice is null, "Earlier saves do not invent Marcus.");
        var eligible = new MarcusAureliusCampPracticeTriggerContext(
            true, true, true, 2, true, true, true, true, false, false, false, false, true);
        Check(MarcusAureliusCampPracticeTriggerPolicy.ShouldInsert(eligible),
            "A later completed combat permits a third-act camp practice.");
        foreach (var blocked in new[]
        {
            eligible with { CurrentActIndex = 1 }, eligible with { AtSafeMapBoundary = false },
            eligible with { IsSingleplayer = false }, eligible with { SourceIsCompletedNonBossCombat = false },
            eligible with { HasClosedZenoRoute = false }, eligible with { HasClosedSenecaReview = false },
            eligible with { HasClosedEpictetusPractice = false }, eligible with { HasPendingZenoOperation = true },
            eligible with { ModelAvailable = false }, eligible with { HasSavedInstance = true },
            eligible with { HasSavedInstance = true, SavedInstanceUsable = true, SavedInstanceClosed = true },
        }) Check(!MarcusAureliusCampPracticeTriggerPolicy.ShouldInsert(blocked),
            "An event-source map, wrong act, unsafe boundary or consumed instance cannot insert.");
        Check(MarcusAureliusCampPracticeTriggerPolicy.ShouldInsert(eligible with
            { HasSavedInstance = true, SavedInstanceUsable = true }),
            "An open saved practice may recover after combat.");

        foreach (MarcusAureliusCampPracticeAction first in new[]
        {
            MarcusAureliusCampPracticeAction.AskNeed, MarcusAureliusCampPracticeAction.StatePlan,
        })
        foreach (MarcusAureliusCampPracticeAction second in new[]
        {
            MarcusAureliusCampPracticeAction.WorkTogether, MarcusAureliusCampPracticeAction.OrganizeAndMark,
        })
        {
            PhilosophyRunState shared = Fixture();
            foreach (MarcusAureliusCampPracticeAction action in new[] { first, second, MarcusAureliusCampPracticeAction.Leave })
            {
                MarcusAureliusCampPracticeState state = shared.MarcusAureliusCampPractice!;
                Check(MarcusAureliusCampPracticeFlow.TryPrepare(state, action)
                    && !MarcusAureliusCampPracticeFlow.TryPrepare(state, action),
                    "Each action has one write-ahead slot.");
                shared = Reload(shared);
                Check(Commit(shared) && !Commit(shared), "A saved choice commits once.");
                shared = Reload(shared);
            }
            MarcusAureliusCampPracticeState finished = shared.MarcusAureliusCampPractice!;
            Check(finished.Closed && finished.ConfirmedActions.SequenceEqual(
                new[] { first, second, MarcusAureliusCampPracticeAction.Leave })
                && shared.EpictetusGuidePractice!.Closed
                && shared.ZenoRoutePayload.State!.Route!.Outcome == ZenoAssentOutcome.NoAssent,
                "Four practical paths close without altering predecessor outcomes.");
        }
        PhilosophyRunState declined = Fixture();
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(declined.MarcusAureliusCampPractice!,
            MarcusAureliusCampPracticeAction.Decline), "Decline is legal.");
        declined = Reload(declined);
        Check(Commit(declined), "Decline commits.");
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(declined.MarcusAureliusCampPractice!,
            MarcusAureliusCampPracticeAction.Leave), "Declined encounter can close.");
        declined = Reload(declined);
        Check(Commit(declined) && Reload(declined).MarcusAureliusCampPractice!.Closed,
            "Declining does not fabricate later camp work.");

        PhilosophyRunState corrupted = Fixture();
        corrupted.MarcusAureliusCampPractice!.ZenoOutcome = ZenoAssentOutcome.Keep;
        ExpectInvalid(corrupted);
        corrupted = Fixture();
        corrupted.EpictetusGuidePractice!.Closed = false;
        ExpectInvalid(corrupted);
        corrupted = Fixture();
        corrupted.MarcusAureliusCampPractice!.EpictetusInstanceId = "another";
        ExpectInvalid(corrupted);
        foreach (string field in new[]
        { "Version", "InstanceId", "RunId", "ZenoOutcome", "EpictetusInstanceId", "Stage", "PendingAction", "ConfirmedActions", "Closed" })
        {
            JsonNode node = JsonSerializer.SerializeToNode(Fixture().MarcusAureliusCampPractice)!;
            node.AsObject().Remove(field);
            Check(!JsonSerializer.Deserialize<MarcusAureliusCampPracticeState>(node)!.IsUsable(),
                "Missing save fields cannot become an invitation.");
        }
        ValidateLocalization();
        RunRedesignedEnc223Checks();
        Console.WriteLine("Marcus Aurelius camp practice checks passed: five legacy paths, ENC-223 Act 2 redesigned paths, Campaign Journal state, saved decisions, strict predecessors and bilingual pages.");
    }

    private static void RunRedesignedEnc223Checks()
    {
        // 1. MarcusCampaignJournalState turn-start & first upgraded play checks.
        var journal = new MarcusCampaignJournalState();
        Check(journal.TryClaimTurnStart() && !journal.TryClaimTurnStart(),
            "ENC-223: turn start claims once per turn.");
        Check(!journal.TryClaimFirstUpgradedCardPlay(isUpgraded: false),
            "ENC-223: unupgraded card play does not trigger energy/draw reward.");
        Check(journal.TryClaimFirstUpgradedCardPlay(isUpgraded: true),
            "ENC-223: first upgraded card play triggers energy/draw reward.");
        Check(!journal.TryClaimFirstUpgradedCardPlay(isUpgraded: true),
            "ENC-223: second upgraded card play in same turn does not retrigger.");
        journal.BeginTurn();
        Check(journal.TryClaimTurnStart() && journal.TryClaimFirstUpgradedCardPlay(isUpgraded: true),
            "ENC-223: next turn resets both turn-start and upgraded-card-play gates.");
        journal.BeginCombat();
        Check(journal.TryClaimTurnStart() && journal.TryClaimFirstUpgradedCardPlay(isUpgraded: true),
            "ENC-223: next combat resets both gates.");

        // 2. Redesigned Act 2 three-page flow: A -> B KeepDuty, A -> B BidFarewell, A -> C LeaveRedesigned.
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        PhilosophyRunState MakeZenoBBase()
        {
            var shared = new PhilosophyRunState
            {
                WesternJourney = new WesternJourneyState
                {
                    CurrentNodeId = ZenoCivicChallengeState.SourceNodeId,
                    EntryNodeId = ZenoCivicChallengeState.SourceNodeId,
                    RouteId = "WESTERN_ROUTE_PLATO_DIVISION",
                    LastFixedAct = 1,
                },
            };
            var zeno = ZenoCivicChallengeState.CreateRedesigned("ZENO_CIVIC_CHALLENGE:77:2");
            Check(ZenoCivicChallengeFlow.TryPrepare(zeno, ZenoCivicAction.OpenPublicRule)
                && ZenoCivicChallengeFlow.TryCommitPending(zeno, shared.WesternJourney, graph), "Open Zeno B.");
            Check(ZenoCivicChallengeFlow.TryPrepare(zeno, ZenoCivicAction.ConfirmPublicRule)
                && ZenoCivicChallengeFlow.TryCommitPending(zeno, shared.WesternJourney, graph), "Commit Zeno B.");
            shared.ZenoCivicChallenge = zeno;
            shared.MarcusAureliusCampPractice = MarcusAureliusCampPracticeState.CreateFromZenoBoltSubKey(
                "MARCUS_AURELIUS_CAMP_PRACTICE:77:2", zeno.InstanceId);
            return Reload(shared);
        }

        // Branch 1: A -> B -> KeepDuty (grants journal, opens Spinoza)
        PhilosophyRunState keepDuty = MakeZenoBBase();
        Check(keepDuty.MarcusAureliusCampPractice!.IsRedesigned
            && keepDuty.MarcusAureliusCampPractice.Stage == MarcusAureliusCampPracticeStage.CampComplaint
            && !keepDuty.MarcusAureliusCampPractice.JournalGranted, "Starts on Page A.");
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(keepDuty.MarcusAureliusCampPractice, MarcusAureliusCampPracticeAction.AskAndRepairBrazier),
            "Page A -> B prepares.");
        keepDuty = Reload(keepDuty);
        Check(MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(keepDuty.MarcusAureliusCampPractice!, keepDuty.ZenoCivicChallenge!),
            "Page A -> B commits.");
        keepDuty = Reload(keepDuty);
        Check(keepDuty.MarcusAureliusCampPractice!.Stage == MarcusAureliusCampPracticeStage.RepairBrazier
            && !keepDuty.MarcusAureliusCampPractice.Closed, "Lands on Page B.");
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(keepDuty.MarcusAureliusCampPractice, MarcusAureliusCampPracticeAction.KeepDuty),
            "Page B KeepDuty prepares.");
        keepDuty = Reload(keepDuty);
        Check(MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(keepDuty.MarcusAureliusCampPractice!, keepDuty.ZenoCivicChallenge!),
            "Page B KeepDuty commits.");
        keepDuty = Reload(keepDuty);
        Check(keepDuty.MarcusAureliusCampPractice!.Closed && keepDuty.MarcusAureliusCampPractice.JournalGranted,
            "Page B KeepDuty closes and marks JournalGranted.");

        // Branch 2: A -> B -> BidFarewell (keeps sub-key, no successor)
        PhilosophyRunState farewell = MakeZenoBBase();
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(farewell.MarcusAureliusCampPractice!, MarcusAureliusCampPracticeAction.AskAndRepairBrazier)
            && MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(farewell.MarcusAureliusCampPractice!, farewell.ZenoCivicChallenge!),
            "A -> B for farewell.");
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(farewell.MarcusAureliusCampPractice!, MarcusAureliusCampPracticeAction.BidFarewell)
            && MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(farewell.MarcusAureliusCampPractice!, farewell.ZenoCivicChallenge!),
            "B BidFarewell closes.");
        farewell = Reload(farewell);
        Check(farewell.MarcusAureliusCampPractice!.Closed && !farewell.MarcusAureliusCampPractice.JournalGranted,
            "B BidFarewell does not grant journal.");

        // Branch 3: A -> C -> LeaveRedesigned (keeps sub-key, no successor)
        PhilosophyRunState replace = MakeZenoBBase();
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(replace.MarcusAureliusCampPractice!, MarcusAureliusCampPracticeAction.LogAndReplace)
            && MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(replace.MarcusAureliusCampPractice!, replace.ZenoCivicChallenge!),
            "A -> C commits.");
        Check(replace.MarcusAureliusCampPractice!.Stage == MarcusAureliusCampPracticeStage.AssignReplacement,
            "Lands on Page C.");
        Check(MarcusAureliusCampPracticeFlow.TryPrepare(replace.MarcusAureliusCampPractice!, MarcusAureliusCampPracticeAction.LeaveRedesigned)
            && MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(replace.MarcusAureliusCampPractice!, replace.ZenoCivicChallenge!),
            "C LeaveRedesigned closes.");
        replace = Reload(replace);
        Check(replace.MarcusAureliusCampPractice!.Closed && !replace.MarcusAureliusCampPractice.JournalGranted,
            "C LeaveRedesigned does not grant journal.");

        // Codec rejects redesigned Marcus if Zeno predecessor is missing or wrong branch (Page C instead of Page B).
        PhilosophyRunState wrongZeno = MakeZenoBBase();
        wrongZeno.WesternJourney = new WesternJourneyState
        {
            CurrentNodeId = ZenoCivicChallengeState.SourceNodeId,
            EntryNodeId = ZenoCivicChallengeState.SourceNodeId,
            RouteId = "WESTERN_ROUTE_PLATO_DIVISION",
            LastFixedAct = 1,
        };
        wrongZeno.ZenoCivicChallenge = ZenoCivicChallengeState.CreateRedesigned("ZENO_CIVIC_CHALLENGE:77:2");
        Check(ZenoCivicChallengeFlow.TryPrepare(wrongZeno.ZenoCivicChallenge, ZenoCivicAction.OpenConditionalException)
            && ZenoCivicChallengeFlow.TryCommitPending(wrongZeno.ZenoCivicChallenge, wrongZeno.WesternJourney, graph)
            && ZenoCivicChallengeFlow.TryPrepare(wrongZeno.ZenoCivicChallenge, ZenoCivicAction.ConfirmConditionalException)
            && ZenoCivicChallengeFlow.TryCommitPending(wrongZeno.ZenoCivicChallenge, wrongZeno.WesternJourney, graph), "Zeno C.");
        ExpectInvalid(wrongZeno);

        // Relic localization checks.
        foreach (string language in new[] { "zhs", "eng" })
        {
            using JsonDocument relics = JsonDocument.Parse(File.ReadAllText(
                $"content/STS2Philosophers/localization/{language}/relics.json"));
            foreach (string key in new[] { "title", "description", "flavor", "selectionPrompt" })
            {
                Check(relics.RootElement.TryGetProperty($"MARCUS_CAMPAIGN_JOURNAL.{key}", out var val)
                    && !string.IsNullOrWhiteSpace(val.GetString()),
                    $"Missing MARCUS_CAMPAIGN_JOURNAL.{key} in {language}/relics.json.");
            }
        }
    }

    private static PhilosophyRunState Fixture()
    {
        PhilosophyRunState shared = EpictetusGuidePracticeChecks.Fixture();
        foreach (EpictetusGuidePracticeAction action in new[]
        {
            EpictetusGuidePracticeAction.GuideWithReservation,
            EpictetusGuidePracticeAction.EscortCompanion,
            EpictetusGuidePracticeAction.Leave,
        })
        {
            Check(EpictetusGuidePracticeFlow.TryPrepare(shared.EpictetusGuidePractice!, action),
                "Fixture Epictetus action prepares.");
            shared = Reload(shared);
            Check(EpictetusGuidePracticeFlow.TryCommitPending(shared.EpictetusGuidePractice!,
                shared.ZenoRoutePayload.State!.Route!, shared.SenecaDailyReview!),
                "Fixture Epictetus action commits.");
            shared = Reload(shared);
        }
        shared.MarcusAureliusCampPractice = MarcusAureliusCampPracticeState.Create(
            "MARCUS_AURELIUS_CAMP_PRACTICE:42:1", shared.ZenoRoutePayload.State!.Route!,
            shared.EpictetusGuidePractice!);
        return Reload(shared);
    }

    private static PhilosophyRunState Reload(PhilosophyRunState shared) =>
        PhilosophyRunStateCodec.Decode(PhilosophyRunStateCodec.Encode(shared));

    private static bool Commit(PhilosophyRunState shared) =>
        MarcusAureliusCampPracticeFlow.TryCommitPending(shared.MarcusAureliusCampPractice!,
            shared.ZenoRoutePayload.State!.Route!, shared.EpictetusGuidePractice!);

    private static void ExpectInvalid(PhilosophyRunState shared)
    {
        try { _ = PhilosophyRunStateCodec.Encode(shared); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Conflicting Marcus save must be rejected.");
    }

    private static void ValidateLocalization()
    {
        foreach (string language in new[] { "zhs", "eng" })
        {
            using JsonDocument localization = JsonDocument.Parse(File.ReadAllText(
                $"content/STS2Philosophers/localization/{language}/events.json"));
            Check(localization.RootElement.TryGetProperty("MARCUS_AURELIUS_CAMP_PRACTICE.title", out _),
                "The native title is bilingual.");
            foreach (MarcusAureliusCampPracticeStage stage in Enum.GetValues<MarcusAureliusCampPracticeStage>())
            {
                string page = $"MARCUS_AURELIUS_CAMP_PRACTICE.pages.{MarcusAureliusCampPracticeFlow.StageKey(stage)}";
                Check(localization.RootElement.TryGetProperty(page + ".description", out _),
                    "Every page is bilingual.");
                foreach (MarcusAureliusCampPracticeAction action in MarcusAureliusCampPracticeFlow.Options(stage))
                foreach (string suffix in new[] { "title", "description" })
                    Check(localization.RootElement.TryGetProperty(
                        $"{page}.options.{MarcusAureliusCampPracticeFlow.ActionKey(action)}.{suffix}", out _),
                        "Every legal option is bilingual.");
            }
        }
    }
}
