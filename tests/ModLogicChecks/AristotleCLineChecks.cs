using STS2Philosophers;

internal static class AristotleCLineChecks
{
    public static void Run()
    {
        CheckWittgensteinGameRuleCardState();
        CheckCarnapTranslationTableState();
        CheckAustinWitnessSealState();
        CheckWittgensteinRedesignedFlows();
        CheckCarnapAndAustinRedesignedFlows();
    }

    private static void CheckWittgensteinGameRuleCardState()
    {
        var s = new WittgensteinGameRuleCardState();
        s.BeginCombat();
        Assert(s.TryChooseRule(WittgensteinRuleKind.SameCost), "Choose SameCost.");
        Assert(!s.TryChooseRule(WittgensteinRuleKind.SameType), "Rule cannot change mid-combat.");
        s.BeginTurn();
        Assert(!s.ObserveCardPlayed(1, false, 1), "1st card cannot match.");
        Assert(!s.ObserveCardPlayed(2, false, 2), "Different cost must not match.");
        Assert(s.ObserveCardPlayed(1, false, 2), "Consecutive same cost must match.");
        Assert(!s.ObserveCardPlayed(1, false, 2), "Only once per turn.");

        s.BeginCombat();
        Assert(s.TryChooseRule(WittgensteinRuleKind.SameType), "Choose SameType.");
        s.BeginTurn();
        Assert(!s.ObserveCardPlayed(1, false, 1), "1st Attack.");
        Assert(s.ObserveCardPlayed(1, false, 2), "2nd consecutive Attack matches SameType.");
    }

    private static void CheckCarnapTranslationTableState()
    {
        var s = new CarnapTranslationTableState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimTurnSwap(), "First swap in turn must succeed.");
        Assert(!s.TryClaimTurnSwap(), "Second swap in same turn must fail.");
        s.BeginTurn();
        Assert(s.TryClaimTurnSwap(), "Next turn swap must succeed.");
    }

    private static void CheckAustinWitnessSealState()
    {
        var s = new AustinWitnessSealState();
        s.BeginCombat();
        Assert(s.CanReplayNextPower() && s.ObservePowerPlayed(), "1st Power replays.");
        Assert(s.CanReplayNextPower() && s.ObservePowerPlayed(), "2nd Power replays.");
        Assert(!s.CanReplayNextPower() && !s.ObservePowerPlayed(), "3rd Power does not replay.");

        for (int turn = 1; turn <= 4; turn++)
        {
            s.BeginTurn();
            var (t1, buf1) = s.TryClaimKeywordTurnTrigger(true);
            Assert(t1 && buf1 == (turn <= 3), $"Turn {turn}: buffer must cap at 3 per combat while draw continues.");
            var (t2, _) = s.TryClaimKeywordTurnTrigger(true);
            Assert(!t2, "Keyword trigger must occur only once per turn.");
        }
    }

    private static void CheckWittgensteinRedesignedFlows()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var journey = new WesternJourneyState { CurrentNodeId = WittgensteinGameState.EarlySourceNodeId, LastFixedAct = 2 };

        // Act 2 Early
        var act2 = WittgensteinGameState.CreateRedesignedAct2Early("WITTGENSTEIN_GAME:1:2");
        Assert(WittgensteinGameFlow.TryPrepare(act2, WittgensteinGameAction.Act2EarlyPicture)
            && WittgensteinGameFlow.TryCommitPending(act2, journey, graph)
            && act2.Stage == WittgensteinGameStage.Act2EarlyPictureResult, "Act 2 Early -> Page B.");
        Assert(WittgensteinGameFlow.TryPrepare(act2, WittgensteinGameAction.ConfirmAct2EarlyPicture)
            && WittgensteinGameFlow.TryCommitPending(act2, journey, graph)
            && act2.Closed && act2.AdoptedEarlyAct2 && act2.GrantsGameRuleCard, "Act 2 Early B grants Game Rule Card.");

        // Act 3 Late (unlocks Austin)
        var act3Late = WittgensteinGameState.CreateRedesignedAct3Late("WITTGENSTEIN_GAME:1:3");
        Assert(WittgensteinGameFlow.TryPrepare(act3Late, WittgensteinGameAction.Act3LateUsage)
            && WittgensteinGameFlow.TryCommitPending(act3Late, journey, graph)
            && act3Late.Stage == WittgensteinGameStage.Act3LateUsageResult, "Act 3 Late -> Page C.");
        Assert(WittgensteinGameFlow.TryPrepare(act3Late, WittgensteinGameAction.ConfirmAct3LateUsage)
            && WittgensteinGameFlow.TryCommitPending(act3Late, journey, graph)
            && act3Late.Closed && act3Late.AdoptedLateAct3 && !act3Late.GrantsGameRuleCard, "Act 3 Late C unlocks Austin.");

        // Act 3 Russell opening (NEVER unlocks Austin!)
        var act3Russell = WittgensteinGameState.CreateRedesignedAct3Russell("WITTGENSTEIN_GAME:1:3");
        Assert(WittgensteinGameFlow.TryPrepare(act3Russell, WittgensteinGameAction.Act3RussellPicture)
            && WittgensteinGameFlow.TryCommitPending(act3Russell, journey, graph)
            && act3Russell.Stage == WittgensteinGameStage.Act3RussellPictureResult, "Act 3 Russell -> Page B.");
        Assert(WittgensteinGameFlow.TryPrepare(act3Russell, WittgensteinGameAction.ConfirmAct3RussellPicture)
            && WittgensteinGameFlow.TryCommitPending(act3Russell, journey, graph)
            && act3Russell.Closed && act3Russell.GrantsGameRuleCard && !act3Russell.AdoptedLateAct3,
            "Act 3 Russell B grants Game Rule Card and MUST NOT unlock Austin.");
    }

    private static void CheckCarnapAndAustinRedesignedFlows()
    {
        var journey = new WesternJourneyState { CurrentNodeId = WittgensteinGameState.AdoptedNodeId, LastFixedAct = 2 };

        var carnap = CarnapFrameworkChoiceState.CreateRedesigned("CARNAP_FRAMEWORK_CHOICE:1:2");
        Assert(CarnapFrameworkChoiceFlow.TryPrepare(carnap, CarnapFrameworkChoiceAction.RedesignTranslate)
            && CarnapFrameworkChoiceFlow.TryCommitPending(carnap, journey)
            && carnap.Stage == CarnapFrameworkChoiceStage.RedesignTranslateResult, "Carnap -> Page B.");
        Assert(CarnapFrameworkChoiceFlow.TryPrepare(carnap, CarnapFrameworkChoiceAction.ConfirmTranslateTable)
            && CarnapFrameworkChoiceFlow.TryCommitPending(carnap, journey)
            && carnap.Closed && carnap.GrantsTranslationTable && carnap.Cost == 15m,
            "Carnap B costs 15g and grants Translation Table.");

        var austin = AustinSpeechActState.CreateRedesigned("AUSTIN_SPEECH_ACT:1:3");
        Assert(AustinSpeechActFlow.TryPrepare(austin, AustinSpeechActAction.RedesignComplete)
            && AustinSpeechActFlow.TryCommitPending(austin, journey)
            && austin.Stage == AustinSpeechActStage.RedesignCompleteResult, "Austin -> Page B.");
        Assert(AustinSpeechActFlow.TryPrepare(austin, AustinSpeechActAction.ConfirmWitnessSeal)
            && AustinSpeechActFlow.TryCommitPending(austin, journey)
            && austin.Closed && austin.GrantsWitnessSeal && austin.Cost == 0m,
            "Austin B grants Witness Seal with 0 gold cost.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
