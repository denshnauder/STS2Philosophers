using STS2Philosophers;

internal static class AristotleDLineChecks
{
    public static void Run()
    {
        CheckSaussureContrastTypeState();
        CheckLeviStraussWovenSplineState();
        CheckDerridaMarginPencilState();
        CheckDLineEventFlows();
    }

    private static void CheckSaussureContrastTypeState()
    {
        var s = new SaussureContrastTypeState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(!s.ObserveCardPlayed(1, "STRIKE"), "1st Attack.");
        Assert(!s.ObserveCardPlayed(1, "STRIKE"), "Same-named Attack must not trigger.");
        Assert(s.ObserveCardPlayed(1, "BASH"), "2nd differently-named Attack must trigger.");
        Assert(!s.ObserveCardPlayed(1, "CLEAVE"), "Only once per turn.");
        s.BeginTurn();
        Assert(!s.ObserveCardPlayed(1, "STRIKE"), "Reset on next turn.");
        Assert(!s.ObserveCardPlayed(2, "DEFEND"), "Different type resets streak.");
        Assert(s.ObserveCardPlayed(2, "SHRUG"), "2nd differently-named Skill triggers.");
    }

    private static void CheckLeviStraussWovenSplineState()
    {
        var s = new LeviStraussWovenSplineState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimTurnSwap(), "1st swap in turn succeeds.");
        Assert(!s.TryClaimTurnSwap(), "2nd swap in same turn fails.");
        s.BeginTurn();
        Assert(s.TryClaimTurnSwap(), "Next turn swap succeeds.");
    }

    private static void CheckDerridaMarginPencilState()
    {
        var s = new DerridaMarginPencilState();
        s.BeginCombat();
        s.BeginTurn();
        Assert(s.TryClaimTurnStartDraw(), "Turn start draw succeeds once.");
        Assert(!s.TryClaimTurnStartDraw(), "Turn start draw does not repeat.");
        Assert(s.TryClaimTurnEndEffect(), "Turn end effect succeeds once.");
        Assert(!s.TryClaimTurnEndEffect(), "Turn end effect does not repeat.");
    }

    private static void CheckDLineEventFlows()
    {
        WesternRouteGraph graph = WesternRouteGraph.LoadEmbedded();
        var journey = new WesternJourneyState { CurrentNodeId = SaussureSignState.SourceNodeId, LastFixedAct = 1 };

        // Saussure Act 1 ? B -> Adopted + ContrastType
        var s1 = SaussureSignState.CreateRedesignedAt("SAUSSURE_SIGN:1:1", 1);
        Assert(SaussureSignFlow.TryPrepare(s1, SaussureSignAction.Act1Position)
            && SaussureSignFlow.TryCommitPending(s1, journey, graph)
            && s1.Stage == SaussureSignStage.Act1PositionResult, "Saussure Act 1 -> Page B.");
        Assert(SaussureSignFlow.TryPrepare(s1, SaussureSignAction.ConfirmAct1Contrast)
            && SaussureSignFlow.TryCommitPending(s1, journey, graph)
            && s1.Closed && s1.Adopted && s1.GrantsContrastType, "Saussure Act 1 B grants Contrast Type.");

        // Levi-Strauss Act 2 C (keep old relic + colorless card) -> still Adopted -> opens Act 3 Derrida!
        var ls2 = LeviStraussMythState.CreateRedesignedAt("LEVI_STRAUSS_MYTH:1:2", 2);
        Assert(LeviStraussMythFlow.TryPrepare(ls2, LeviStraussMythAction.Act2History)
            && LeviStraussMythFlow.TryCommitPending(ls2, journey, graph)
            && ls2.Stage == LeviStraussMythStage.Act2HistoryResult, "Levi-Strauss Act 2 -> Page C.");
        Assert(LeviStraussMythFlow.TryPrepare(ls2, LeviStraussMythAction.ConfirmAct2History)
            && LeviStraussMythFlow.TryCommitPending(ls2, journey, graph)
            && ls2.Closed && ls2.Adopted && ls2.GrantsColorlessCard && !ls2.GrantsWovenSpline,
            "Levi-Strauss Act 2 C adopts while keeping Contrast Type.");

        // Derrida Act 3 B -> Margin Pencil
        var d3 = DerridaDeconstructionState.CreateRedesigned("DERRIDA_DECONSTRUCTION:1:3");
        Assert(DerridaDeconstructionFlow.TryPrepare(d3, DerridaDeconstructionAction.Act3Invert)
            && DerridaDeconstructionFlow.TryCommitPending(d3, journey, graph)
            && d3.Stage == DerridaDeconstructionStage.Act3InvertResult, "Derrida Act 3 -> Page B.");
        Assert(DerridaDeconstructionFlow.TryPrepare(d3, DerridaDeconstructionAction.ConfirmMarginPencil)
            && DerridaDeconstructionFlow.TryCommitPending(d3, journey, graph)
            && d3.Closed && d3.GrantsMarginPencil, "Derrida Act 3 B grants Margin Pencil.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
