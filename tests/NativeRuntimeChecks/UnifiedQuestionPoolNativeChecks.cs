using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using STS2Philosophers;
using static NativeRuntimeFixture;

/// <summary>
/// ENC-205 native verification: real ActModel.PullNextEvent + RelicModel.ModifyNextEvent
/// unified equal-probability pool across V eligible vanilla events and P distinct eligible
/// philosophy question events, including Plato Division Act 1 (Montesquieu + Zeno),
/// mutual exclusion after resolution, fixed-event exclusion, open-event resume without reroll,
/// seed determinism without native RNG mutation, and non-event room preservation.
/// </summary>
internal static class UnifiedQuestionPoolNativeChecks
{
    private static readonly Assembly Mod = typeof(PlatoCivicSeal).Assembly;
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static Type T(string name) => Mod.GetType("STS2Philosophers." + name)!;
    private static object? Call(string type, string method, params object?[] args) => T(type)
        .GetMethods(Methods).Single(c => c.Name == method && c.GetParameters().Length == args.Length)
        .Invoke(null, args);
    private static object Get(object obj, string name) => obj.GetType().GetProperty(name, Methods)!.GetValue(obj)!;
    private static void Put(object obj, string name, object? value) => obj.GetType().GetProperty(name, Methods)!.SetValue(obj, value);
    private static string Encode(object shared) => (string)Call("PhilosophyRunStateCodec", "Encode", shared)!;

    private static void SetPoolSelector(Func<int, int>? selector) =>
        T("NativeQuestionNodeEvents").GetProperty("PoolIndexSelectorForTests", Methods)!.SetValue(null, selector);

    private static List<EventModel> VanillaEvents(int count)
    {
        List<EventModel> list = [];
        foreach (Type t in typeof(EventModel).Assembly.GetTypes()
            .Where(type => !type.IsAbstract
                && type.Namespace == "MegaCrit.Sts2.Core.Models.Events"
                && typeof(EventModel).IsAssignableFrom(type)
                && !typeof(AncientEventModel).IsAssignableFrom(type)
                && type.GetConstructor(Type.EmptyTypes) is not null
                && type.GetMethod(nameof(EventModel.IsAllowed))!.DeclaringType == typeof(EventModel))
            .OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            ModelDb.Inject(t);
            list.Add(ModelDb.GetById<EventModel>(ModelDb.GetId(t)));
            if (list.Count >= count) break;
        }
        Check(list.Count == count, $"Expected at least {count} simple vanilla events, found {list.Count}.");
        return list;
    }

    private sealed class PoolMap : ActMap
    {
        private readonly MapPoint[,] _grid = new MapPoint[3, 2];
        protected override MapPoint[,] Grid => _grid;
        public override MapPoint StartingMapPoint => Point;
        public override MapPoint BossMapPoint => Right;
        internal MapPoint Point { get; } = new(1, 0) { PointType = MapPointType.Unknown };
        internal MapPoint Left { get; } = new(0, 1) { PointType = MapPointType.Monster };
        internal MapPoint Right { get; } = new(2, 1) { PointType = MapPointType.Monster };
        internal PoolMap()
        {
            _grid[1, 0] = Point; _grid[0, 1] = Left; _grid[2, 1] = Right;
            Point.AddChildPoint(Left); Point.AddChildPoint(Right);
        }
    }

    private static (NativeRuntimeFixture Fixture, RunState Run, PoolMap Map, RoomSet Pool, List<EventModel> Vanilla)
        BuildRun(Type relicType, int actIndex, int vanillaCount, string seed = "205205205", bool inCombat = false)
    {
        Set(RunManager.Instance, "State", null);
        NativeRuntimeFixture fixture = new(relicType);
        if (!inCombat) Set(CombatManager.Instance, "_turnState", null);
        RunState run = (RunState)RuntimeHelpers.GetUninitializedObject(typeof(RunState));
        Set(run, "_players", new List<MegaCrit.Sts2.Core.Entities.Players.Player> { fixture.Player });
        Set(run, "_currentActIndex", actIndex);
        Set(run, "Rng", new RunRngSet(seed));
        Set(run, "ActFloor", 2);
        Set(run, "_currentRooms", new List<AbstractRoom>());
        Set(run, "_allCards", new List<CardModel>());
        Set(run, "Modifiers", Array.Empty<ModifierModel>());
        Set(run, "RunModels", Array.Empty<RunModel>());
        Set(run, "BadgeModels", Array.Empty<BadgeModel>());
        ModelDb.Inject(typeof(MultiplayerScalingModel));
        Set(fixture.Player, "Deck", new CardPile(MegaCrit.Sts2.Core.Entities.Cards.PileType.Deck));
        Set(fixture.Player, "_runState", run);
        Set(fixture.Player, "<RelicGrabBag>k__BackingField", new RelicGrabBag());
        Set(run, "<SharedRelicGrabBag>k__BackingField", new RelicGrabBag());
        Set(fixture.Combat, "RunState", run);
        PoolMap map = new();
        Set(run, "Map", map);
        Set(run, "_visitedMapCoords", new List<MapCoord> { map.Point.coord });
        Set(run, "_mapPointHistory", Enumerable.Range(0, actIndex + 1).Select(_ => new List<MapPointHistoryEntry>
        {
            new() { MapPointType = MapPointType.Monster, Rooms = [new() { RoomType = RoomType.Monster }], PlayerStats = [new() { PlayerId = fixture.Player.NetId }] },
        }).ToList());
        Set(run, "_visitedEventIds", new HashSet<ModelId>());
        Set(run, "UnlockState", new UnlockState(Array.Empty<string>(), Array.Empty<ModelId>(), 1));
        Set(run, "Odds", new MegaCrit.Sts2.Core.Odds.RunOddsSet(run.Rng.UnknownMapPoint));
        List<EventModel> vanilla = VanillaEvents(vanillaCount);
        RoomSet pool = new();
        Set(pool, "events", new List<EventModel>(vanilla));
        ActModel act = (ActModel)RuntimeHelpers.GetUninitializedObject(typeof(Overgrowth));
        Set(act, "_rooms", pool);
        Set(run, "Acts", new ActModel[] { act, act, act });
        Set(RunManager.Instance, "State", run);
        Set(RunManager.Instance, "ShouldSave", true);
        Set(RunManager.Instance, "NetService", new NetSingleplayerGameService());
        return (fixture, run, map, pool, vanilla);
    }

    private static object ConfigurePlatoRoute(RunState run, NativeRuntimeFixture fixture, string routeId, string sealVariant)
    {
        var seal = (PlatoCivicSeal)fixture.Relic;
        Put(seal, "SealVariantPayload", sealVariant);
        object?[] q = [run, null];
        Call("PhilosophyRunStateService", "TryGet", q);
        object shared = q[1]!;
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;
        object journey = graph.GetType().GetMethod("Start", Methods)!.Invoke(graph, ["PLATO__FREEDOM_AND_INSTITUTIONS__CORE"])!;
        Put(journey, "RouteId", routeId);
        Put(journey, "RouteRules", true);
        Put(journey, "LastFixedAct", 1);
        Put(shared, "WesternJourney", journey);
        object doctrine = Activator.CreateInstance(shared.GetType().GetProperty("CurrentDoctrine", Methods)!.PropertyType)!;
        Put(doctrine, "ThinkerId", "PLATO");
        Put(doctrine, "DoctrineId", "PLATO_CIVIC_SEAL");
        Put(shared, "CurrentDoctrine", doctrine);
        var behaviors = (System.Collections.IDictionary)Get(shared, "ActBehaviorStates")!;
        object behavior = Activator.CreateInstance(T("ActBehaviorState"))!;
        Put(behavior, "ActIndex", 0);
        Put(behavior, "CompletedCombatCount", 1);
        behaviors[0] = behavior;
        return shared;
    }

    public static async Task Run()
    {
        ModelDb.Inject(typeof(MontesquieuBalance));
        ModelDb.Inject(typeof(ZenoCivicChallenge));
        ModelDb.Inject(typeof(SmithSympathy));
        ModelDb.Inject(typeof(HanFeiPublicStandard));
        ModelDb.Inject(typeof(RouteTurnQuestion));

        RunManager manager = RunManager.Instance;
        RunState? prior = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        bool priorSave = manager.ShouldSave, priorTest = TestMode.IsOn;
        object? priorTurn = typeof(CombatManager).GetField("_turnState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(CombatManager.Instance);
        object? priorNetwork = manager.NetService;
        try
        {
            TestMode.IsOn = true;
            SetPoolSelector(null);

            CheckZeroPhilosophyCandidates();
            CheckOnePhilosophyCandidate();
            CheckPlatoDivisionTwoCandidatesAndExclusions();
            CheckFixedEventsExcludedFromQuestionPool();
            CheckOpenEventResumesWithoutReroll();
            CheckSeedDeterminismAndNonEventRooms();
            await CheckZenoRedesignedBranchesAndBoltSubKeyAsync();
            await CheckMillRedesignedAndFurnaceOrderStubAsync();
            await CheckAristotleRedesignedAndRotationLedgerAsync();
            await CheckVoltaireAndBannedPamphletAsync();
            await CheckMarcusAureliusAndCampaignJournalAsync();
            await CheckAugustineAndPromiseWaxAsync();
            await CheckLutherAndCrossedSignatureAsync();
            await CheckHobbesAndMasterKeyAsync();
            await CheckArendtAndBlankSeatAsync();
            await CheckSpinozaClearLensAsync();
            await CheckKantAndCityGateRuleAsync();
            await CheckAquinasAndSideGateKeyAsync();
            await CheckRawlsAndVeilClothAsync();
            await CheckDescartesThinkingLensFourVariantsAsync();
            await CheckLockeAndBerkeleyAsync();
            await CheckHumeKantKnowledgeAndHusserlAct3Async();
            await CheckLegislationBranchRelicsAsync();
            await CheckIntuitionBranchRelicsAsync();
            await CheckSubtletyBranchRelicsAsync();
            await CheckAristotleTabletVariantsAsync();
            await CheckAristotleBLineAsync();
            await CheckAristotleCLineAsync();
            await CheckAristotleDLineAsync();
            await CheckRousseauStoneVariantsAsync();

            Console.WriteLine("Unified question pool native checks passed (ENC-205): 0/1/2 philosophy candidates with V vanilla events, exact 1/(V+P) slot positions, zero side effects when listed or when vanilla wins, Plato Division Montesquieu+Zeno coexistence and post-resolution exclusion, fixed ancient event exclusion (Han Fei / Act 2 fixed), open-event reload without reroll, seed determinism without native RNG mutation, and non-event room preservation.");
        }
        finally
        {
            SetPoolSelector(null);
            Set(manager, "State", prior);
            Set(manager, "ShouldSave", priorSave);
            Set(manager, "NetService", priorNetwork);
            Set(CombatManager.Instance, "_turnState", priorTurn);
            TestMode.IsOn = priorTest;
        }
    }

    private static void CheckZeroPhilosophyCandidates()
    {
        // Act 3 with XunziShengMo (Han Fei is Act 3 fixed, NOT a '?' event): 0 philosophy candidates.
        ModelDb.Inject(typeof(XunziShengMo));
        var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 2, 5);
        var shengMo = (XunziShengMo)ModelDb.Relic<XunziShengMo>().ToMutable();
        shengMo.Owner = fixture.Player;
        var relics = (List<RelicModel>)fixture.Player.Relics;
        relics.Clear();
        relics.Add(shengMo);
        object?[] q = [run, null];
        Call("PhilosophyRunStateService", "TryGet", q);
        string before = Encode(q[1]!);
        bool selectorCalled = false;
        SetPoolSelector(total => { selectorCalled = true; return total - 1; });
        EventModel chosen = run.Act.PullNextEvent(run);
        SetPoolSelector(null);
        Check(!selectorCalled && Equals(chosen.Id, vanilla[0].Id) && Encode(q[1]!) == before,
            "With 0 eligible philosophy candidates (including Act 3 Han Fei fixed excluded from '?'), PullNextEvent must return vanilla without invoking pool selection or mutating state.");
    }

    private static void CheckOnePhilosophyCandidate()
    {
        // Exchange PlatoCivicSeal in Act 1 '?': 4 vanilla + 1 philosophy (SmithSympathy) = 5 slots.
        const int V = 4;
        for (int idx = 0; idx <= V; idx++)
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, V);
            object shared = ConfigurePlatoRoute(run, fixture, "SYMPATHY_AND_PUBLIC_ACTION", "exchange");
            string before = Encode(shared);
            int observedTotal = -1;
            int captured = idx;
            SetPoolSelector(total => { observedTotal = total; return captured; });
            EventModel chosen = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(observedTotal == V + 1, $"Expected total pool size {V + 1}, got {observedTotal}.");
            if (idx < V)
            {
                string after = Encode(shared);
                Check(vanilla.Any(v => Equals(v.Id, chosen.Id)) && after == before,
                    $"Vanilla slot {idx}/{V + 1} must return vanilla and leave shared state untouched; chosen={chosen.Id.Entry}, beforeLen={before.Length}, afterLen={after.Length}, diff={(after == before ? "none" : after)}");
            }
            else
            {
                Check(chosen is SmithSympathy,
                    $"Philosophy slot {idx}/{V + 1} must select SmithSympathy, got {chosen.GetType().Name}.");
            }
        }
    }

    private static void CheckPlatoDivisionTwoCandidatesAndExclusions()
    {
        // Division PlatoCivicSeal in Act 1 '?': V=4 vanilla + 2 philosophy (MontesquieuBalance, ZenoCivicChallenge) = 6 slots.
        const int V = 4;
        for (int idx = 0; idx < V + 2; idx++)
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, V);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            string before = Encode(shared);
            int observedTotal = -1;
            int captured = idx;
            SetPoolSelector(total => { observedTotal = total; return captured; });
            EventModel chosen = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(observedTotal == V + 2, $"Plato Division Act 1 must form pool size {V + 2}, got {observedTotal}.");
            if (idx < V)
            {
                Check(vanilla.Any(v => Equals(v.Id, chosen.Id)) && Encode(shared) == before,
                    $"Slot {idx}/{V + 2} must return vanilla with zero side effects (no mutual exclusion triggered by listing); chosen={chosen.Id.Entry}, sameState={Encode(shared) == before}.");
            }
            else if (idx == V)
            {
                Check(chosen is MontesquieuBalance,
                    $"Slot {idx}/{V + 2} must select MontesquieuBalance, got {chosen.GetType().Name}.");
            }
            else
            {
                Check(chosen is ZenoCivicChallenge,
                    $"Slot {idx}/{V + 2} must select ZenoCivicChallenge, got {chosen.GetType().Name}.");
            }
        }

        // Montesquieu first (B Accept AND C Decline) both exclude Zeno in Act 1 even when holding Division seal.
        foreach (string actionName in new[] { "BalanceFactions", "PreservePrivilege" })
        {
            var (fixture, run, _, pool, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object graph = Call("WesternRouteGraph", "LoadEmbedded")!;
            object mState = Call("MontesquieuBalanceState", "CreateActOneQuestion", "MONTESQUIEU_BALANCE:POOL:1")!;
            object act = Enum.Parse(T("MontesquieuBalanceAction"), actionName);
            object leave = Enum.Parse(T("MontesquieuBalanceAction"), "Leave");
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, act)!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, leave)!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!,
                $"Montesquieu {actionName} must commit cleanly.");
            Put(shared, "MontesquieuBalance", mState);

            bool selectorCalled = false;
            SetPoolSelector(total => { selectorCalled = true; return total - 1; });
            EventModel next = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(!selectorCalled && Equals(next.Id, vanilla[0].Id),
                $"After Montesquieu {actionName}, Zeno must be excluded from Act 1 '?' pool.");
        }

        // Zeno first (B/C) excludes Montesquieu in Act 1 even when still holding Division seal.
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object graph = Call("WesternRouteGraph", "LoadEmbedded")!;
            // Reserve Act 1 question and close Zeno (simulating Zeno B/C while keeping Division seal).
            Check((bool)graph.GetType().GetMethod("TryReserveQuestion", Methods)!.Invoke(graph, [journey, 1])!,
                "Reserving Act 1 question for Zeno must succeed.");
            object zState = Call("ZenoCivicChallengeState", "Create", "ZENO_CIVIC_CHALLENGE:POOL:1")!;
            Put(zState, "Closed", true);
            Put(shared, "ZenoCivicChallenge", zState);

            bool selectorCalled = false;
            SetPoolSelector(total => { selectorCalled = true; return total - 1; });
            EventModel next = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(!selectorCalled && Equals(next.Id, vanilla[0].Id),
                "After Zeno B/C resolves Act 1 question, Montesquieu must be excluded from Act 1 '?' pool.");
        }
    }

    private static void CheckFixedEventsExcludedFromQuestionPool()
    {
        // Act 2 '?' with Division PlatoCivicSeal: Montesquieu is Act 2 FIXED, must NOT enter '?' pool.
        var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 1, 3);
        object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
        object journey = Get(shared, "WesternJourney");
        Put(journey, "LastFixedAct", 2);
        bool selectorCalled = false;
        SetPoolSelector(total => { selectorCalled = true; return total - 1; });
        EventModel chosen = run.Act.PullNextEvent(run);
        SetPoolSelector(null);
        Check(!selectorCalled && Equals(chosen.Id, vanilla[0].Id),
            "Act 2 fixed Montesquieu must never enter the Act 2 '?' event pool.");
    }

    private static void CheckOpenEventResumesWithoutReroll()
    {
        // Open SmithSympathy saved in shared: reloading and entering '?' must resume SmithSympathy
        // even when pool selector would force vanilla (index 0).
        var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 4);
        object shared = ConfigurePlatoRoute(run, fixture, "SYMPATHY_AND_PUBLIC_ACTION", "exchange");
        object sState = Call("SmithSympathyState", "CreateActOneQuestion", "SMITH_SYMPATHY:OPEN:1")!;
        Put(shared, "SmithSympathy", sState);
        // Simulate save/load round-trip
        object reloaded = Call("PhilosophyRunStateCodec", "Decode", Encode(shared))!;
        Call("PhilosophyRunStateService", "Restore", run, reloaded);

        bool selectorCalled = false;
        SetPoolSelector(_ => { selectorCalled = true; return 0; });
        EventModel resumed = run.Act.PullNextEvent(run);
        SetPoolSelector(null);
        Check(!selectorCalled && resumed is SmithSympathy,
            "An already-open philosophy event must resume on reload without rerolling.");
    }

    private static void CheckSeedDeterminismAndNonEventRooms()
    {
        // Same seed + coord produces identical choice and leaves run.Rng untouched.
        SetPoolSelector(null);
        var (f1, r1, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 4, seed: "777777");
        ConfigurePlatoRoute(r1, f1, "CHECKS_AND_JUSTICE", "division");
        string rngBefore = JsonSerializer.Serialize(r1.Rng.ToSerializable());
        EventModel c1 = r1.Act.PullNextEvent(r1);
        Check(JsonSerializer.Serialize(r1.Rng.ToSerializable()) == rngBefore,
            "Unified pool draw must not consume native run RNG.");

        var (f2, r2, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 4, seed: "777777");
        ConfigurePlatoRoute(r2, f2, "CHECKS_AND_JUSTICE", "division");
        EventModel c2 = r2.Act.PullNextEvent(r2);
        Check(Equals(c1.Id, c2.Id), "Same run seed and node must deterministically pick the same event.");

        // Non-Unknown map point (Shop / Monster) must never trigger philosophy pooling.
        var (f3, r3, m3, _, v3) = BuildRun(typeof(PlatoCivicSeal), 0, 4, seed: "777777");
        ConfigurePlatoRoute(r3, f3, "CHECKS_AND_JUSTICE", "division");
        m3.Point.PointType = MapPointType.Shop;
        SetPoolSelector(total => total - 1);
        EventModel shopCheck = f3.Relic.ModifyNextEvent(v3[0]);
        SetPoolSelector(null);
        Check(ReferenceEquals(shopCheck, v3[0]),
            "Non-Unknown map points (e.g. Shop) must remain completely untouched by philosophy pooling.");
    }

    private static async Task CheckZenoRedesignedBranchesAndBoltSubKeyAsync()
    {
        ModelDb.Inject(typeof(ZenoBoltSubKey));
        ModelDb.Inject(typeof(MarcusAureliusCampPractice));
        ModelDb.Inject(typeof(AugustinePromise));
        ModelDb.Inject(typeof(KantUniversalization));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Zeno Page D farewell keeps Montesquieu eligible in subsequent Act 1 '?' AND Act 2 fixed if missed,
        //    and does NOT re-offer Zeno, including across save/load.
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            // Draw Zeno from the unified pool (V=3, candidates=[MontesquieuBalance, ZenoCivicChallenge] -> index 4 = Zeno)
            SetPoolSelector(_ => 4);
            EventModel firstDraw = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(firstDraw is ZenoCivicChallenge, "Slot 4 of 5 must draw ZenoCivicChallenge.");
            object zeno = Get(shared, "ZenoCivicChallenge");
            Check((bool)Get(zeno, "IsRedesigned"), "Division Act 1 Zeno must be created in redesigned Version 2 mode.");
            // Commit Page A -> D -> FarewellZeno
            object keepLock = Enum.Parse(T("ZenoCivicAction"), "KeepOriginalLock");
            object farewell = Enum.Parse(T("ZenoCivicAction"), "FarewellZeno");
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, keepLock)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, farewell)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Zeno Page D farewell must commit cleanly.");
            // Save/load round-trip after Zeno D
            object reloaded = Call("PhilosophyRunStateCodec", "Decode", Encode(shared))!;
            Call("PhilosophyRunStateService", "Restore", run, reloaded);
            shared = reloaded;
            journey = Get(shared, "WesternJourney");

            // Next Act 1 '?': ONLY Montesquieu is eligible alongside V=3 vanilla (total=4, Zeno excluded!)
            int observedTotal = -1;
            SetPoolSelector(total => { observedTotal = total; return total - 1; });
            EventModel afterD = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(observedTotal == 4 && afterD is MontesquieuBalance,
                $"After Zeno D farewell + reload, next Act 1 '?' must have pool size 4 (3 vanilla + Montesquieu only), got total={observedTotal}, chosen={afterD.GetType().Name}.");

            // If Montesquieu is then accepted in Act 1, Act 2 fixed hands over to Kant (Montesquieu does NOT repeat in Act 2).
            object mState = Get(shared, "MontesquieuBalance");
            object mAccept = Enum.Parse(T("MontesquieuBalanceAction"), "BalanceFactions");
            object mLeave = Enum.Parse(T("MontesquieuBalanceAction"), "Leave");
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, mAccept)!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, mLeave)!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!,
                "Montesquieu Act 1 accept after Zeno D must commit cleanly.");
            Set(run, "_currentActIndex", 1);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepKant = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepKant)!
                && prepKant[1] is EventRoom { CanonicalEvent: KantUniversalization },
                "After Zeno D -> Montesquieu Act 1 accept, Act 2 fixed must open Kant (no repeat Montesquieu).");
        }

        // 2. Zeno Page D -> Montesquieu NOT drawn in Act 1 -> Act 2 fixed opens Montesquieu by default.
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            SetPoolSelector(_ => 4);
            Check(run.Act.PullNextEvent(run) is ZenoCivicChallenge, "Draw Zeno.");
            SetPoolSelector(null);
            journey = Get(shared, "WesternJourney");
            object zeno = Get(shared, "ZenoCivicChallenge");
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "KeepOriginalLock"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "FarewellZeno"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Commit Zeno D.");
            Set(run, "_currentActIndex", 1);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepMont = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepMont)!
                && prepMont[1] is EventRoom { CanonicalEvent: MontesquieuBalance },
                "After Zeno D with Montesquieu not drawn in Act 1, Act 2 fixed must open MontesquieuBalance.");
        }

        // 3. Zeno Page B (PublicRule + ZenoBoltSubKey) -> excludes Montesquieu in Act 1 '?' AND Act 2 fixed opens MarcusAureliusCampPractice.
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            SetPoolSelector(_ => 4);
            Check(run.Act.PullNextEvent(run) is ZenoCivicChallenge, "Draw Zeno for Page B.");
            SetPoolSelector(null);
            journey = Get(shared, "WesternJourney");
            object zeno = Get(shared, "ZenoCivicChallenge");
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "OpenPublicRule"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "ConfirmPublicRule"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Commit Zeno Page B.");
            // Simulate Page B relic swap: remove PlatoCivicSeal, add ZenoBoltSubKey
            var subKey = (ZenoBoltSubKey)ModelDb.Relic<ZenoBoltSubKey>().ToMutable();
            subKey.Owner = fixture.Player;
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(subKey);
            bool called = false;
            SetPoolSelector(t => { called = true; return t - 1; });
            EventModel nextQ = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(!called && vanilla.Any(v => Equals(v.Id, nextQ.Id)),
                "After Zeno Page B, Montesquieu must be excluded from Act 1 '?'.");
            Set(run, "_currentActIndex", 1);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepMarcus = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepMarcus)!
                && prepMarcus[1] is EventRoom { CanonicalEvent: MarcusAureliusCampPractice },
                "After Zeno Page B with ZenoBoltSubKey, Act 2 fixed must open MarcusAureliusCampPractice, got "
                + (prepMarcus[1] is EventRoom er ? er.CanonicalEvent.GetType().Name : "none") + ".");
        }

        // 4. Zeno Page C (ConditionalException, keeps Division PlatoCivicSeal) -> excludes Montesquieu in Act 1 '?' AND Act 2 fixed opens AugustinePromise.
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 0, 3);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            SetPoolSelector(_ => 4);
            Check(run.Act.PullNextEvent(run) is ZenoCivicChallenge, "Draw Zeno for Page C.");
            SetPoolSelector(null);
            journey = Get(shared, "WesternJourney");
            object zeno = Get(shared, "ZenoCivicChallenge");
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "OpenConditionalException"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "ConfirmConditionalException"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Commit Zeno Page C.");
            bool called = false;
            SetPoolSelector(t => { called = true; return t - 1; });
            EventModel nextQ = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(!called && vanilla.Any(v => Equals(v.Id, nextQ.Id)),
                "After Zeno Page C (still holding Division seal), Montesquieu must be excluded from Act 1 '?'.");
            Set(run, "_currentActIndex", 1);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAug = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAug)!
                && prepAug[1] is EventRoom { CanonicalEvent: AugustinePromise },
                "After Zeno Page C (keeping Division seal), Act 2 fixed must open AugustinePromise, got "
                + (prepAug[1] is EventRoom er ? er.CanonicalEvent.GetType().Name : "none") + ".");
        }

        // 5. ZenoBoltSubKey native combat verification:
        //    1st card sets type (no trigger), different type (no trigger), 1st same-type returns exact card to hand,
        //    sets 0-cost ONLY on exact card (not same-name copy), grants 6 Block, once per turn, survives reload.
        {
            var (combatFixture, _, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 1, inCombat: true);
            var subKey = (ZenoBoltSubKey)ModelDb.Relic<ZenoBoltSubKey>().ToMutable();
            subKey.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(subKey);
            await subKey.BeforeCombatStart();

            CardModel MakeCard(Type cardType, PileType pile)
            {
                ModelDb.Inject(cardType);
                CardModel c = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(cardType)), combatFixture.Player);
                if (pile == PileType.Hand) combatFixture.PlayerState.Hand.AddInternal(c, silent: true);
                else combatFixture.PlayerState.DiscardPile.AddInternal(c, silent: true);
                return c;
            }
            async Task TriggerPlay(CardModel c, PileType defaultResultPile = PileType.Discard)
            {
                if (c.Pile?.Type == PileType.Hand)
                    combatFixture.PlayerState.Hand.RemoveInternal(c, silent: true);
                else if (c.Pile?.Type == PileType.Discard)
                    combatFixture.PlayerState.DiscardPile.RemoveInternal(c, silent: true);
                combatFixture.PlayerState.PlayPile.AddInternal(c, silent: true);
                var resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo
                {
                    EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0,
                };
                CardLocation resultLoc = subKey.ModifyCardPlayResultLocation(
                    c, isAutoPlay: false, resources, new CardLocation { pileType = defaultResultPile });
                await subKey.AfterCardPlayed(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(),
                    new CardPlay { Player = combatFixture.Player, Card = c, IsAutoPlay = false,
                        Target = null, ResultPile = resultLoc.pileType, PlayIndex = 0, PlayCount = 1,
                        Resources = resources });
                combatFixture.PlayerState.PlayPile.RemoveInternal(c, silent: true);
                if (resultLoc.pileType == PileType.Hand)
                    combatFixture.PlayerState.Hand.AddInternal(c, silent: true);
                else if (resultLoc.pileType == PileType.Exhaust)
                    combatFixture.PlayerState.ExhaustPile.AddInternal(c, silent: true);
                else
                    combatFixture.PlayerState.DiscardPile.AddInternal(c, silent: true);
            }

            CardModel atk1 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);
            CardModel skl1 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad), PileType.Hand);
            CardModel atk2 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);
            CardModel atk2Copy = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);
            CardModel atk3 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);

            int block0 = combatFixture.Player.Creature.Block;
            // 1st card (Attack) establishes type -> no trigger
            await TriggerPlay(atk1);
            Check(combatFixture.Player.Creature.Block == block0 && atk1.Pile?.Type == PileType.Discard,
                "1st card of turn must only establish type without triggering Bolt Sub-Key.");
            // Different type (Skill) -> no trigger
            await TriggerPlay(skl1);
            Check(combatFixture.Player.Creature.Block == block0 && skl1.Pile?.Type == PileType.Discard,
                "Different card type must not trigger Bolt Sub-Key.");
            // 1st subsequent same-type card (atk2) in real PlayPile->ModifyCardPlayResultLocation->AfterCardPlayed->ResultPile order
            await TriggerPlay(atk2);
            Check(combatFixture.Player.Creature.Block == block0 + 6,
                $"Bolt Sub-Key must grant 6 Block on first same-type match, got {combatFixture.Player.Creature.Block - block0}.");
            Check(combatFixture.PlayerState.Hand.Cards.Any(h => ReferenceEquals(h, atk2)) && atk2.Pile?.Type == PileType.Hand,
                "Bolt Sub-Key must return exact matching card to Hand in real OnPlayWrapper sequence.");
            Check(subKey.TryModifyEnergyCostInCombat(atk2, 1m, out decimal cost2) && cost2 == 0m,
                "Returned card must have 0 energy cost this turn.");
            Check(!subKey.TryModifyEnergyCostInCombat(atk2Copy, 1m, out _),
                "Same-name copy in hand must NOT receive Bolt Sub-Key 0-cost discount.");
            // 3rd Attack same turn -> once per turn, no second trigger
            await TriggerPlay(atk3);
            Check(combatFixture.Player.Creature.Block == block0 + 6 && atk3.Pile?.Type == PileType.Discard,
                "Bolt Sub-Key must trigger at most once per turn.");
            // Mid-turn save/restore preserves 0-cost for exact atk2 only
            string savedPayload = subKey.BoltSubKeyTurnPayload;
            var restoredKey = (ZenoBoltSubKey)ModelDb.Relic<ZenoBoltSubKey>().ToMutable();
            restoredKey.Owner = combatFixture.Player;
            Put(restoredKey, "BoltSubKeyTurnPayload", savedPayload);
            Check(restoredKey.TryModifyEnergyCostInCombat(atk2, 1m, out decimal restoredCost) && restoredCost == 0m,
                "Restored Bolt Sub-Key must keep 0-cost on exact returned card.");
            Check(!restoredKey.TryModifyEnergyCostInCombat(atk2Copy, 1m, out _),
                "Restored Bolt Sub-Key must NOT discount same-name copy.");

            // Cross-turn reset + Exhaust-bound card must NOT return to Hand or become 0-cost
            Set(combatFixture.PlayerState, "<TurnNumber>k__BackingField", 2);
            await subKey.AfterPlayerTurnStartLate(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), combatFixture.Player);
            Check(!subKey.TryModifyEnergyCostInCombat(atk2, 1m, out _), "Next turn must clear Bolt Sub-Key 0-cost.");
            CardModel nextAtk1 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);
            CardModel nextExhaustAtk = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad), PileType.Hand);
            await TriggerPlay(nextAtk1);
            await TriggerPlay(nextExhaustAtk, PileType.Exhaust);
            Check(nextExhaustAtk.Pile?.Type == PileType.Exhaust
                && !combatFixture.PlayerState.Hand.Cards.Any(h => ReferenceEquals(h, nextExhaustAtk))
                && !subKey.TryModifyEnergyCostInCombat(nextExhaustAtk, 1m, out _),
                "Exhaust-bound same-type card must stay in Exhaust and not receive 0-cost.");
        }
    }

    private static async Task CheckMillRedesignedAndFurnaceOrderStubAsync()
    {
        ModelDb.Inject(typeof(MillHarm));
        ModelDb.Inject(typeof(MillFurnaceOrderStub));
        ModelDb.Inject(typeof(ArendtBeginning));
        ModelDb.Inject(typeof(SmithSpectatorLedger));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.WeakPower));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Real Act 1 Smith early accept -> Act 2 fixed Mill (redesigned Version 2, opens once)
        //    -> Page B commits WESTERN_EDGE_055 -> Act 3 does NOT repeat Mill.
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "SYMPATHY_AND_PUBLIC_ACTION", "exchange");
            object journey = Get(shared, "WesternJourney");
            SetPoolSelector(total => total - 1);
            Check(run.Act.PullNextEvent(run) is SmithSympathy, "Act 1 Exchange '?' selects SmithSympathy.");
            SetPoolSelector(null);
            object smith = Get(shared, "SmithSympathy");
            Check((bool)Call("SmithSympathyFlow", "TryPrepare", smith, Enum.Parse(T("SmithSympathyAction"), "SympathyOrder"))!
                && (bool)Call("SmithSympathyFlow", "TryCommitPending", smith, journey, graph)!
                && (bool)Call("SmithSympathyFlow", "TryPrepare", smith, Enum.Parse(T("SmithSympathyAction"), "Leave"))!
                && (bool)Call("SmithSympathyFlow", "TryCommitPending", smith, journey, graph)!,
                "Act 1 Smith early accept commits cleanly.");
            // Swap to Sympathy SmithSpectatorLedger
            var ledger = (SmithSpectatorLedger)ModelDb.Relic<SmithSpectatorLedger>().ToMutable();
            ledger.Owner = fixture.Player;
            Put(ledger, "LedgerVariantPayload", "sympathy");
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(ledger);

            Set(run, "_currentActIndex", 1);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepMill = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepMill)!
                && prepMill[1] is EventRoom { CanonicalEvent: MillHarm },
                "Act 2 fixed after Act 1 Smith early accept must open MillHarm.");
            object mill = Get(shared, "MillHarm");
            Check((bool)Get(mill, "IsRedesigned") && (int)Get(mill, "ActIndex") == 2,
                "Act 2 Smith-line Mill must be redesigned Version 2.");
            Check((bool)Call("MillHarmFlow", "TryPrepare", mill, Enum.Parse(T("MillHarmAction"), "OpenPublicAction"))!
                && (bool)Call("MillHarmFlow", "TryCommitPending", mill, journey, graph)!
                && (bool)Call("MillHarmFlow", "TryPrepare", mill, Enum.Parse(T("MillHarmAction"), "ConfirmPublicAction"))!
                && (bool)Call("MillHarmFlow", "TryCommitPending", mill, journey, graph)!
                && (bool)Get(mill, "GrantsFurnaceOrderStub"),
                "Act 2 Mill Page B must commit WESTERN_EDGE_055 and mark GrantsFurnaceOrderStub.");

            // Act 3 fixed must NOT reopen MillHarm.
            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            bool openedAct3 = (bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!;
            Check(!openedAct3 || prepAct3[1] is not EventRoom { CanonicalEvent: MillHarm },
                "MillHarm must not repeat in Act 3 after resolving in Act 2.");
        }

        // 2. MillFurnaceOrderStub native combat checks:
        //    +1 Energy at turn start, fully blocked hit ignored, self-damage ignored,
        //    unblocked enemy hit applies 2 Weak + draws 2 cards once per turn,
        //    same-turn enemy Status card does NOT re-trigger, next turn resets and enemy Status card triggers!
        {
            var (combatFixture, _, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 1, inCombat: true);
            var stub = (MillFurnaceOrderStub)ModelDb.Relic<MillFurnaceOrderStub>().ToMutable();
            stub.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(stub);
            await stub.BeforeCombatStart();

            // Put 6 cards in draw pile so Draw(2) can be observed cleanly
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            for (int i = 0; i < 6; i++)
            {
                CardModel c = combatFixture.Combat.CreateCard(
                    ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))),
                    combatFixture.Player);
                combatFixture.PlayerState.DrawPile.AddInternal(c, silent: true);
            }
            var enemy = combatFixture.Combat.Enemies[0];
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();

            // Turn 1: +1 Energy at turn start (idempotent)
            int energy0 = combatFixture.PlayerState.Energy;
            await stub.AfterPlayerTurnStart(ctx, combatFixture.Player);
            await stub.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Energy == energy0 + 1,
                $"MillFurnaceOrderStub must grant +1 Energy once per turn start, got +{combatFixture.PlayerState.Energy - energy0}.");

            // Fully blocked enemy hit -> MUST NOT trigger or consume budget
            int hand0 = combatFixture.PlayerState.Hand.Cards.Count;
            var blockedResult = new MegaCrit.Sts2.Core.Entities.Creatures.DamageResult(
                combatFixture.Player.Creature, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move)
            { BlockedDamage = 8, UnblockedDamage = 0 };
            await stub.AfterDamageReceived(ctx, combatFixture.Player.Creature, blockedResult,
                MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, enemy, null);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 0
                && combatFixture.PlayerState.Hand.Cards.Count == hand0,
                "Fully blocked enemy hit must NOT trigger MillFurnaceOrderStub.");

            // Self-damage -> MUST NOT trigger or consume budget
            var selfHit = new MegaCrit.Sts2.Core.Entities.Creatures.DamageResult(
                combatFixture.Player.Creature, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered)
            { UnblockedDamage = 3 };
            await stub.AfterDamageReceived(ctx, combatFixture.Player.Creature, selfHit,
                MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, combatFixture.Player.Creature, null);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 0
                && combatFixture.PlayerState.Hand.Cards.Count == hand0,
                "Self-damage must NOT trigger MillFurnaceOrderStub.");

            // Unblocked enemy hit -> triggers! +2 Weak to enemy, +2 draw
            var enemyHit = new MegaCrit.Sts2.Core.Entities.Creatures.DamageResult(
                combatFixture.Player.Creature, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move)
            { UnblockedDamage = 5 };
            await stub.AfterDamageReceived(ctx, combatFixture.Player.Creature, enemyHit,
                MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, enemy, null);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 2
                && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 2,
                $"Unblocked enemy hit must apply 2 Weak and draw 2 cards; weak={enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>()}, drew={combatFixture.PlayerState.Hand.Cards.Count - hand0}.");

            // Same turn: enemy-injected Status card must NOT trigger again (shared per-turn budget)
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn));
            CardModel status1 = combatFixture.Combat.CreateCard(
                ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn))),
                combatFixture.Player);
            await stub.AfterCardChangedPiles(status1, PileType.None, enemy.Monster);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 2
                && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 2,
                "Enemy-injected Status card in same turn after enemy damage must NOT re-trigger MillFurnaceOrderStub.");

            // Next turn reset: player-sourced Status card ignored, then enemy-injected Status card triggers!
            await stub.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            CardModel playerSourceCard = combatFixture.Combat.CreateCard(
                ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))),
                combatFixture.Player);
            CardModel statusPlayer = combatFixture.Combat.CreateCard(
                ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn))),
                combatFixture.Player);
            await stub.AfterCardChangedPiles(statusPlayer, PileType.None, playerSourceCard);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 2
                && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 2,
                "Player-sourced Status card must NOT trigger MillFurnaceOrderStub.");

            CardModel statusEnemy = combatFixture.Combat.CreateCard(
                ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn))),
                combatFixture.Player);
            await stub.AfterCardChangedPiles(statusEnemy, PileType.None, enemy.Monster);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 4
                && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 4,
                $"Next turn enemy-injected Status card must apply +2 Weak and draw +2 cards; weak={enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>()}, hand={combatFixture.PlayerState.Hand.Cards.Count}.");

            // Same turn after Status trigger: unblocked enemy hit must NOT trigger again
            await stub.AfterDamageReceived(ctx, combatFixture.Player.Creature, enemyHit,
                MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, enemy, null);
            Check(enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.WeakPower>() == 4
                && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 4,
                "Enemy damage in same turn after enemy Status trigger must NOT re-trigger MillFurnaceOrderStub.");
        }
    }

    private static async Task CheckAristotleRedesignedAndRotationLedgerAsync()
    {
        ModelDb.Inject(typeof(AristotleCivicInquiry));
        ModelDb.Inject(typeof(AristotleRotationLedger));
        ModelDb.Inject(typeof(HobbesAuthorizedSovereignty));
        ModelDb.Inject(typeof(AquinasBridgeNotice));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Aristotle Page B (SoleSeal) -> Act 3 fixed opens HobbesAuthorizedSovereignty;
        //    Aristotle Page C (Rotation) -> Act 3 fixed opens AquinasBridgeNotice.
        foreach (bool soleSeal in new[] { true, false })
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            Put(journey, "LastFixedAct", 2);
            var behaviors = (System.Collections.IDictionary)Get(shared, "ActBehaviorStates")!;
            object beh1 = Activator.CreateInstance(T("ActBehaviorState"))!;
            Put(beh1, "ActIndex", 1);
            Put(beh1, "CompletedCombatCount", 1);
            behaviors[1] = beh1;

            object mState = Call("MontesquieuBalanceState", "CreateAt", "MONTESQUIEU_BALANCE:ARIS:2", 2, "WESTERN_EDGE_114")!;
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, Enum.Parse(T("MontesquieuBalanceAction"), "PreservePrivilege"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, Enum.Parse(T("MontesquieuBalanceAction"), "Leave"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!,
                "Decline Montesquieu in Act 2.");
            Put(shared, "MontesquieuBalance", mState);

            SetPoolSelector(total => total - 1);
            Check(run.Act.PullNextEvent(run) is AristotleCivicInquiry,
                "Act 2 '?' after declining Montesquieu must draw AristotleCivicInquiry from unified pool.");
            SetPoolSelector(null);
            object aris = Get(shared, "AristotleCivicInquiry");
            string first = soleSeal ? "OpenSoleSeal" : "OpenRotation";
            string second = soleSeal ? "ConfirmSoleSeal" : "ConfirmRotation";
            Check((bool)Call("AristotleCivicInquiryFlow", "TryPrepare", aris, Enum.Parse(T("AristotleCivicInquiryAction"), first))!
                && (bool)Call("AristotleCivicInquiryFlow", "TryCommitPending", aris, journey, graph)!
                && (bool)Call("AristotleCivicInquiryFlow", "TryPrepare", aris, Enum.Parse(T("AristotleCivicInquiryAction"), second))!
                && (bool)Call("AristotleCivicInquiryFlow", "TryCommitPending", aris, journey, graph)!,
                $"Commit Aristotle {second}.");

            var ledger = (AristotleRotationLedger)ModelDb.Relic<AristotleRotationLedger>().ToMutable();
            ledger.Owner = fixture.Player;
            Put(ledger, "LedgerVariantPayload", soleSeal ? "sole_seal" : "rotation");
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(ledger);

            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!,
                $"Act 3 fixed after Aristotle {(soleSeal ? "SoleSeal" : "Rotation")} must open a room.");
            if (soleSeal)
                Check(prepAct3[1] is EventRoom { CanonicalEvent: HobbesAuthorizedSovereignty },
                    "Aristotle SoleSeal must hand Act 3 fixed to HobbesAuthorizedSovereignty.");
            else
                Check(prepAct3[1] is EventRoom { CanonicalEvent: AquinasBridgeNotice },
                    "Aristotle Rotation must hand Act 3 fixed to AquinasBridgeNotice.");
        }

        // 2. AristotleRotationLedger SoleSeal (独印) native combat check:
        //    0 prior cards -> +0; 2 non-attack cards -> 1st Attack +8; 2nd Attack +0; next turn resets.
        {
            var (combatFixture, _, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 1, inCombat: true);
            var ledger = (AristotleRotationLedger)ModelDb.Relic<AristotleRotationLedger>().ToMutable();
            ledger.Owner = combatFixture.Player;
            Put(ledger, "LedgerVariantPayload", "sole_seal");
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(ledger);
            await ledger.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel skl1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel skl2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel atk1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel atk2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            var enemy = combatFixture.Combat.Enemies[0];

            Check(ledger.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk1, null) == 0m,
                "With 0 prior cards, SoleSeal adds 0 damage.");
            CardPlay MakePlay(CardModel c) => new()
            {
                Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = null,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };
            await ledger.AfterCardPlayed(ctx, MakePlay(skl1));
            await ledger.AfterCardPlayed(ctx, MakePlay(skl2));
            Check(ledger.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk1, null) == 8m,
                "After 2 prior cards, 1st Attack must gain +8 additive damage.");
            await ledger.AfterCardPlayed(ctx, MakePlay(atk1));
            Check(ledger.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk2, null) == 0m,
                "2nd Attack in same turn must gain +0 additive damage.");
        }

        // 3. AristotleRotationLedger Rotation (轮班) native combat check:
        //    1st placement (Attack) -> top of DrawPile, no bonus draw/upgrade;
        //    2nd placement (Skill != Attack) -> top of DrawPile, +1 draw next turn AND permanently upgrades card once per combat;
        //    3rd placement (Attack != Skill) after reload -> +1 draw next turn, NO second permanent upgrade!
        {
            var (combatFixture, _, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 0, 1, inCombat: true);
            var ledger = (AristotleRotationLedger)ModelDb.Relic<AristotleRotationLedger>().ToMutable();
            ledger.Owner = combatFixture.Player;
            Put(ledger, "LedgerVariantPayload", "rotation");
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(ledger);
            await ledger.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel atk = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel skl = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel atk2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            combatFixture.PlayerState.Hand.AddInternal(atk, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(skl, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(atk2, silent: true);
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();

            // 1st placement: Attack -> no upgrade, no bonus draw
            MethodInfo placeMethod = typeof(AristotleRotationLedger).GetMethod("ApplyRotationPlacementAsync", Methods)!;
            await (Task)placeMethod.Invoke(ledger, [atk])!;
            Check(ReferenceEquals(combatFixture.PlayerState.DrawPile.Cards[0], atk) && !atk.IsUpgraded,
                "1st Rotation placement moves card to top of DrawPile without upgrading.");

            // 2nd placement: Skill != Attack -> permanently upgrades Skill AND schedules +1 draw next turn
            await (Task)placeMethod.Invoke(ledger, [skl])!;
            Check(ReferenceEquals(combatFixture.PlayerState.DrawPile.Cards[0], skl) && skl.IsUpgraded,
                "1st type-change Rotation placement must move Skill to top of DrawPile and upgrade it.");

            // Next turn start draws +1 card
            int handBefore = combatFixture.PlayerState.Hand.Cards.Count;
            await ledger.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Hand.Cards.Count == handBefore + 1,
                "Rotation type-change must draw 1 extra card at start of next turn.");

            // Reload payload and place 3rd card (Attack != Skill): must NOT upgrade a second time!
            string savedPayload = ledger.LedgerCombatPayload;
            var restored = (AristotleRotationLedger)ModelDb.Relic<AristotleRotationLedger>().ToMutable();
            restored.Owner = combatFixture.Player;
            Put(restored, "LedgerVariantPayload", "rotation");
            Put(restored, "LedgerCombatPayload", savedPayload);
            await (Task)placeMethod.Invoke(restored, [atk2])!;
            Check(!atk2.IsUpgraded,
                "After reload, Rotation must NOT permanently upgrade a second card in the same combat.");
        }
    }

    private static async Task CheckVoltaireAndBannedPamphletAsync()
    {
        ModelDb.Inject(typeof(VoltairePublicCritique));
        ModelDb.Inject(typeof(VoltaireBannedPamphlet));
        ModelDb.Inject(typeof(MontesquieuThreeCabinetCharter));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Act 2 fixed Montesquieu + MontesquieuThreeCabinetCharter -> Act 2 '?' draws VoltairePublicCritique
        //    -> Act 3 fixed opens KantUniversalization.
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            Put(journey, "LastFixedAct", 2);
            object mState = Call("MontesquieuBalanceState", "CreateAt", "MONTESQUIEU_BALANCE:VOLT:2", 2, "WESTERN_EDGE_114")!;
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, Enum.Parse(T("MontesquieuBalanceAction"), "BalanceFactions"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mState, Enum.Parse(T("MontesquieuBalanceAction"), "Leave"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mState, journey, graph)!,
                "Act 2 fixed Montesquieu accept commits cleanly.");
            Put(shared, "MontesquieuBalance", mState);

            var charter = (MontesquieuThreeCabinetCharter)ModelDb.Relic<MontesquieuThreeCabinetCharter>().ToMutable();
            charter.Owner = fixture.Player;
            Put(charter, "CharterVariantPayload", "interlock");
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(charter);

            SetPoolSelector(total => total - 1);
            Check(run.Act.PullNextEvent(run) is VoltairePublicCritique,
                "Act 2 '?' after Act 2 fixed Montesquieu with Charter must draw VoltairePublicCritique.");
            SetPoolSelector(null);

            // Commit Page B (ProtectSpeech -> Leave)
            object vState = Get(shared, "VoltairePublicCritique");
            Call("VoltaireToleranceFlow", "Apply", vState, Enum.Parse(T("VoltaireToleranceAction"), "ProtectSpeech"));
            Call("VoltaireToleranceFlow", "Apply", vState, Enum.Parse(T("VoltaireToleranceAction"), "Leave"));

            // Act 3 fixed opens KantUniversalization
            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepKant = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepKant)!
                && prepKant[1] is EventRoom { CanonicalEvent: KantUniversalization },
                "After Voltaire in Act 2, Act 3 fixed must open KantUniversalization.");
        }

        // 2. Act 1 early Montesquieu (IsEarlyQuestion == true) must NOT enter VoltairePublicCritique in Act 2 '?'.
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object mEarly = Call("MontesquieuBalanceState", "CreateActOneQuestion", "MONTESQUIEU_BALANCE:VOLT:1")!;
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mEarly, Enum.Parse(T("MontesquieuBalanceAction"), "BalanceFactions"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mEarly, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mEarly, Enum.Parse(T("MontesquieuBalanceAction"), "Leave"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mEarly, journey, graph)!,
                "Act 1 early Montesquieu accept commits cleanly.");
            Put(shared, "MontesquieuBalance", mEarly);
            Put(journey, "LastFixedAct", 2);

            var charter = (MontesquieuThreeCabinetCharter)ModelDb.Relic<MontesquieuThreeCabinetCharter>().ToMutable();
            charter.Owner = fixture.Player;
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(charter);

            SetPoolSelector(total => total - 1);
            EventModel picked = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            Check(picked is not VoltairePublicCritique && vanilla.Any(v => Equals(v.Id, picked.Id)),
                "Act 1 early Montesquieu must NOT unlock VoltairePublicCritique in Act 2 '?'.");
        }

        // 3. VoltaireBannedPamphlet native combat check:
        //    +1 ModifyHandDraw, playable Strike does NOT trigger, each Unplayable Burn/Curse triggers +6 Block & 8 AoE damage.
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var pamphlet = (VoltaireBannedPamphlet)ModelDb.Relic<VoltaireBannedPamphlet>().ToMutable();
            pamphlet.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(pamphlet);
            await combatFixture.Begin();

            Check(pamphlet.ModifyHandDraw(combatFixture.Player, 5m) == 6m,
                "VoltaireBannedPamphlet must add +1 to ModifyHandDraw.");

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn));
            CardModel strike = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel burn1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn))), combatFixture.Player);
            CardModel burn2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Burn))), combatFixture.Player);
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            var enemy = combatFixture.Combat.Enemies[0];
            int block0 = combatFixture.Player.Creature.Block;
            int hp0 = enemy.CurrentHp;

            // Playable Attack -> no trigger
            await pamphlet.AfterCardDrawn(ctx, strike, true);
            Check(combatFixture.Player.Creature.Block == block0 && enemy.CurrentHp == hp0,
                "Playable Attack card must NOT trigger VoltaireBannedPamphlet.");

            // 1st Unplayable Burn -> +6 Block, 8 damage to enemy
            await pamphlet.AfterCardDrawn(ctx, burn1, true);
            Check(combatFixture.Player.Creature.Block == block0 + 6 && enemy.CurrentHp == hp0 - 8,
                $"1st Unplayable Burn must grant +6 Block and deal 8 damage; block={combatFixture.Player.Creature.Block - block0}, dmg={hp0 - enemy.CurrentHp}.");

            // 2nd Unplayable Burn in same turn -> triggers again per card! (+12 Block, 16 total damage)
            await pamphlet.AfterCardDrawn(ctx, burn2, false);
            Check(combatFixture.Player.Creature.Block == block0 + 12 && enemy.CurrentHp == hp0 - 16,
                $"2nd Unplayable Burn must also trigger (+12 Block, 16 dmg total); block={combatFixture.Player.Creature.Block - block0}, dmg={hp0 - enemy.CurrentHp}.");
        }
    }

    private static async Task CheckMarcusAureliusAndCampaignJournalAsync()
    {
        ModelDb.Inject(typeof(ZenoCivicChallenge));
        ModelDb.Inject(typeof(ZenoBoltSubKey));
        ModelDb.Inject(typeof(MarcusAureliusCampPractice));
        ModelDb.Inject(typeof(MarcusCampaignJournal));
        ModelDb.Inject(typeof(SpinozaCauseNetwork));

        // 1. Act 2 fixed after Zeno Page B + ZenoBoltSubKey -> MarcusAureliusCampPractice (Version 2)
        //    Page B KeepDuty -> swaps to MarcusCampaignJournal and opens Act 3 fixed SpinozaCauseNetwork.
        //    Page B BidFarewell / Page C LeaveRedesigned -> keeps ZenoBoltSubKey and does NOT open Spinoza.
        foreach (string branch in new[] { "keep_duty", "bid_farewell", "replace_leave" })
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            var subKey = (ZenoBoltSubKey)ModelDb.Relic<ZenoBoltSubKey>().ToMutable();
            subKey.Owner = fixture.Player;
            var initRelics = (List<RelicModel>)fixture.Player.Relics;
            initRelics.Clear();
            initRelics.Add(subKey);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object graph = Call("WesternRouteGraph", "LoadEmbedded")!;
            object zeno = Call("ZenoCivicChallengeState", "CreateRedesigned", $"ZENO_CIVIC_CHALLENGE:{run.Rng.Seed}:1")!;
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "OpenPublicRule"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "ConfirmPublicRule"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Zeno Page B must commit cleanly.");
            Put(shared, "ZenoCivicChallenge", zeno);

            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct2 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct2)!
                && prepAct2[1] is EventRoom { CanonicalEvent: MarcusAureliusCampPractice },
                $"Act 2 fixed after Zeno B + ZenoBoltSubKey must open MarcusAureliusCampPractice ({branch}).");

            object marcus = Get(shared, "MarcusAureliusCampPractice");
            Check((bool)Get(marcus, "IsRedesigned"), "Marcus state must be Version 2 redesigned.");
            string firstAct = branch == "replace_leave" ? "LogAndReplace" : "AskAndRepairBrazier";
            string secondAct = branch switch
            {
                "keep_duty" => "KeepDuty",
                "bid_farewell" => "BidFarewell",
                _ => "LeaveRedesigned",
            };
            Check((bool)Call("MarcusAureliusCampPracticeFlow", "TryPrepare", marcus, Enum.Parse(T("MarcusAureliusCampPracticeAction"), firstAct))!
                && (bool)Call("MarcusAureliusCampPracticeFlow", "TryCommitPendingRedesigned", marcus, zeno)!
                && (bool)Call("MarcusAureliusCampPracticeFlow", "TryPrepare", marcus, Enum.Parse(T("MarcusAureliusCampPracticeAction"), secondAct))!
                && (bool)Call("MarcusAureliusCampPracticeFlow", "TryCommitPendingRedesigned", marcus, zeno)!,
                $"Marcus branch {branch} must commit cleanly.");

            var relics = (List<RelicModel>)fixture.Player.Relics;
            if (branch == "keep_duty")
            {
                var journal = (MarcusCampaignJournal)ModelDb.Relic<MarcusCampaignJournal>().ToMutable();
                journal.Owner = fixture.Player;
                relics.Clear();
                relics.Add(journal);
            }

            // Advance to Act 3 fixed boundary
            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            bool openedAct3 = (bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!;
            if (branch == "keep_duty")
            {
                Check(openedAct3 && prepAct3[1] is EventRoom { CanonicalEvent: SpinozaCauseNetwork },
                    "Marcus KeepDuty + MarcusCampaignJournal must open SpinozaCauseNetwork at Act 3 fixed.");
            }
            else
            {
                Check(!openedAct3 || prepAct3[1] is not EventRoom { CanonicalEvent: SpinozaCauseNetwork },
                    $"Marcus {branch} must NOT open SpinozaCauseNetwork at Act 3 fixed.");
            }
        }

        // 2. MarcusCampaignJournal native combat check:
        //    - Turn 1: preselected upgradable card upgrades for this combat + grants 6 Block;
        //      unupgraded card play gives no reward; 1st upgraded play grants +1 Energy & draw 1; 2nd upgraded play gives nothing.
        //    - Turn 2: empty hand still grants 6 Block safely.
        //    - Turn 3: only already-upgraded cards in hand still grants 6 Block safely, and 1st upgraded play triggers again.
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var journal = (MarcusCampaignJournal)ModelDb.Relic<MarcusCampaignJournal>().ToMutable();
            journal.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(journal);
            await combatFixture.Begin();
            await journal.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel strike1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel strike2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel defend = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel draw1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel draw2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            combatFixture.PlayerState.Hand.AddInternal(strike1, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(strike2, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(defend, silent: true);
            combatFixture.PlayerState.DrawPile.AddInternal(draw1, silent: true);
            combatFixture.PlayerState.DrawPile.AddInternal(draw2, silent: true);

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            MethodInfo applyTurnStart = typeof(MarcusCampaignJournal).GetMethod("ApplyTurnStartAsync", Methods)!;
            CardPlay MakePlay(CardModel c) => new()
            {
                Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = null,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };

            // Turn 1
            int block0 = combatFixture.Player.Creature.Block;
            await (Task)applyTurnStart.Invoke(journal, [ctx, strike1])!;
            Check(strike1.IsUpgraded && !strike2.IsUpgraded, "Turn 1 must upgrade selected card in combat.");
            Check(combatFixture.Player.Creature.Block == block0 + 6, "Turn 1 must grant 6 Block.");

            int energy0 = combatFixture.PlayerState.Energy;
            int hand0 = combatFixture.PlayerState.Hand.Cards.Count;
            await journal.AfterCardPlayed(ctx, MakePlay(defend));
            Check(combatFixture.PlayerState.Energy == energy0 && combatFixture.PlayerState.Hand.Cards.Count == hand0,
                "Playing unupgraded card must NOT grant energy or draw.");

            await journal.AfterCardPlayed(ctx, MakePlay(strike1));
            Check(combatFixture.PlayerState.Energy == energy0 + 1 && combatFixture.PlayerState.Hand.Cards.Count == hand0 + 1,
                "First upgraded card played in turn must grant +1 Energy and draw 1 card.");

            // Upgrade strike2 manually and play it in same turn -> must NOT retrigger!
            MegaCrit.Sts2.Core.Commands.CardCmd.Upgrade(strike2);
            int energy1 = combatFixture.PlayerState.Energy;
            int hand1 = combatFixture.PlayerState.Hand.Cards.Count;
            await journal.AfterCardPlayed(ctx, MakePlay(strike2));
            Check(combatFixture.PlayerState.Energy == energy1 && combatFixture.PlayerState.Hand.Cards.Count == hand1,
                "Second upgraded card played in same turn must NOT retrigger.");

            // Turn 2: empty hand -> still grants 6 Block safely!
            await journal.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            foreach (var c in combatFixture.PlayerState.Hand.Cards.ToArray())
                combatFixture.PlayerState.Hand.RemoveInternal(c, silent: true);
            int blockBeforeEmpty = combatFixture.Player.Creature.Block;
            await journal.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.Player.Creature.Block == blockBeforeEmpty + 6,
                "Empty hand at turn start must still grant 6 Block without error.");

            // Turn 3: only already-upgraded cards in hand -> still grants 6 Block, and 1st upgraded play retriggers!
            await journal.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            combatFixture.PlayerState.Hand.AddInternal(strike1, silent: true);
            int blockBeforeNoUpgradable = combatFixture.Player.Creature.Block;
            await journal.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.Player.Creature.Block == blockBeforeNoUpgradable + 6,
                "Hand with no upgradable cards must still grant 6 Block without error.");

            int energy2 = combatFixture.PlayerState.Energy;
            int hand2 = combatFixture.PlayerState.Hand.Cards.Count;
            await journal.AfterCardPlayed(ctx, MakePlay(strike1));
            Check(combatFixture.PlayerState.Energy == energy2 + 1 && combatFixture.PlayerState.Hand.Cards.Count == hand2 + 1,
                "Next turn resets first upgraded play trigger (+1 Energy & draw 1).");
        }
    }

    private static async Task CheckAugustineAndPromiseWaxAsync()
    {
        ModelDb.Inject(typeof(ZenoCivicChallenge));
        ModelDb.Inject(typeof(AugustinePromise));
        ModelDb.Inject(typeof(AugustinePromiseWax));
        ModelDb.Inject(typeof(LutherSignedCare));
        ModelDb.Inject(typeof(AquinasBridgeNotice));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Act 2 fixed after Zeno C + PlatoCivicSeal (Division) -> redesigned AugustinePromise (Version 2)
        //    Page B (Wax) & Page C (Division Seal) both unlock Act 2 '?' Luther AND Act 3 fixed Aquinas.
        //    Page D (Declined) unlocks NEITHER Luther nor Aquinas.
        foreach (string branch in new[] { "public_guarantee", "shared_labor", "declined" })
        {
            var (fixture, run, _, _, vanilla) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object zeno = Call("ZenoCivicChallengeState", "CreateRedesigned", $"ZENO_CIVIC_CHALLENGE:{run.Rng.Seed}:1")!;
            Check((bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "OpenConditionalException"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!
                && (bool)Call("ZenoCivicChallengeFlow", "TryPrepare", zeno, Enum.Parse(T("ZenoCivicAction"), "ConfirmConditionalException"))!
                && (bool)Call("ZenoCivicChallengeFlow", "TryCommitPending", zeno, journey, graph)!,
                "Zeno Page C must commit cleanly.");
            Put(shared, "ZenoCivicChallenge", zeno);

            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct2 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct2)!
                && prepAct2[1] is EventRoom { CanonicalEvent: AugustinePromise },
                $"Act 2 fixed after Zeno C + Division Seal must open AugustinePromise ({branch}).");

            object aug = Get(shared, "AugustinePromise");
            Check((bool)Get(aug, "IsRedesigned"), "Augustine state must be Version 2 redesigned.");
            string firstAct = branch switch
            {
                "public_guarantee" => "StampPublicGuarantee",
                "shared_labor" => "JoinBarbicanLabor",
                _ => "ShelveOldLedger",
            };
            string secondAct = branch switch
            {
                "public_guarantee" => "ConfirmPublicGuarantee",
                "shared_labor" => "ConfirmSharedLabor",
                _ => "BidFarewell",
            };
            Check((bool)Call("AugustinePromiseFlow", "TryPrepare", aug, Enum.Parse(T("AugustinePromiseAction"), firstAct))!
                && (bool)Call("AugustinePromiseFlow", "TryCommitPending", aug, journey, graph)!
                && (bool)Call("AugustinePromiseFlow", "TryPrepare", aug, Enum.Parse(T("AugustinePromiseAction"), secondAct))!
                && (bool)Call("AugustinePromiseFlow", "TryCommitPending", aug, journey, graph)!,
                $"Augustine branch {branch} must commit cleanly.");

            var relics = (List<RelicModel>)fixture.Player.Relics;
            if (branch == "public_guarantee")
            {
                var wax = (AugustinePromiseWax)ModelDb.Relic<AugustinePromiseWax>().ToMutable();
                wax.Owner = fixture.Player;
                relics.Clear();
                relics.Add(wax);
            }

            // Act 2 '?' unified pool check for LutherSignedCare
            SetPoolSelector(total => total - 1);
            EventModel pickedQ2 = run.Act.PullNextEvent(run);
            SetPoolSelector(null);
            if (branch is "public_guarantee" or "shared_labor")
            {
                Check(pickedQ2 is LutherSignedCare,
                    $"Augustine {branch} must allow drawing LutherSignedCare in Act 2 '?'.");
            }
            else
            {
                Check(pickedQ2 is not LutherSignedCare && vanilla.Any(v => Equals(v.Id, pickedQ2.Id)),
                    "Augustine declined must NOT unlock LutherSignedCare in Act 2 '?'.");
            }

            // Act 3 fixed boundary check for AquinasBridgeNotice
            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            bool openedAct3 = (bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!;
            if (branch is "public_guarantee" or "shared_labor")
            {
                Check(openedAct3 && prepAct3[1] is EventRoom { CanonicalEvent: AquinasBridgeNotice },
                    $"Augustine {branch} must open AquinasBridgeNotice at Act 3 fixed.");
            }
            else
            {
                Check(!openedAct3 || prepAct3[1] is not EventRoom { CanonicalEvent: AquinasBridgeNotice },
                    "Augustine declined must NOT open AquinasBridgeNotice at Act 3 fixed.");
            }
        }

        // 2. AugustinePromiseWax native combat check:
        //    - Turn 1: seal Strike -> removed from Hand + 12 Block
        //    - Turn 2: exact Strike instance returned to Hand, upgraded for combat, 0-cost on Turn 2
        //    - Turn 3: no longer 0-cost
        //    - Mid-combat reload between Turn 1 and Turn 2 recovers card without loss or duplicate return!
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var wax = (AugustinePromiseWax)ModelDb.Relic<AugustinePromiseWax>().ToMutable();
            wax.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(wax);
            await combatFixture.Begin();
            await wax.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            CardModel strike = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            combatFixture.PlayerState.Hand.AddInternal(strike, silent: true);

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            MethodInfo handleTurnStart = typeof(AugustinePromiseWax).GetMethod("HandleTurnStartAsync", Methods)!;

            // Turn 1: seal strike
            Set(combatFixture.PlayerState, "TurnNumber", 1);
            int block0 = combatFixture.Player.Creature.Block;
            await (Task)handleTurnStart.Invoke(wax, [ctx, strike])!;
            Check(!combatFixture.PlayerState.Hand.Cards.Contains(strike),
                "Sealed card must be removed from hand during Turn 1.");
            Check(combatFixture.Player.Creature.Block == block0 + 12,
                "Sealing a card at combat start must grant 12 Block.");
            string savedBetweenTurns = wax.WaxCombatPayload;

            // Turn 2: return exact card, upgraded, 0 cost
            Set(combatFixture.PlayerState, "TurnNumber", 2);
            await wax.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Hand.Cards.Contains(strike) && strike.IsUpgraded,
                "Turn 2 must return exact sealed Strike to hand and upgrade it in combat.");
            Check(wax.TryModifyEnergyCostInCombat(strike, 1m, out decimal costT2) && costT2 == 0m,
                "Returned card must cost 0 on Turn 2.");

            // Turn 3: no longer 0 cost
            Set(combatFixture.PlayerState, "TurnNumber", 3);
            await wax.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(!wax.TryModifyEnergyCostInCombat(strike, 1m, out _),
                "Returned card must NOT stay 0-cost on Turn 3.");

            // Reload recovery test: fresh relic restored from Turn 1 payload recovers card on Turn 2 without loss or duplicate!
            var restoredWax = (AugustinePromiseWax)ModelDb.Relic<AugustinePromiseWax>().ToMutable();
            restoredWax.Owner = combatFixture.Player;
            restoredWax.WaxCombatPayload = savedBetweenTurns;
            foreach (var c in combatFixture.PlayerState.Hand.Cards.ToArray())
                combatFixture.PlayerState.Hand.RemoveInternal(c, silent: true);
            Set(combatFixture.PlayerState, "TurnNumber", 2);
            await restoredWax.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Hand.Cards.Count == 1 && combatFixture.PlayerState.Hand.Cards[0].IsUpgraded,
                "Reloaded wax must recover sealed card on Turn 2 upgraded.");
            Set(combatFixture.PlayerState, "TurnNumber", 3);
            await restoredWax.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Hand.Cards.Count == 1,
                "Reloaded wax must NOT duplicate return on Turn 3.");
        }
    }

    private static async Task CheckLutherAndCrossedSignatureAsync()
    {
        ModelDb.Inject(typeof(LutherSignedCare));
        ModelDb.Inject(typeof(LutherCrossedSignature));
        ModelDb.Inject(typeof(AugustinePromise));
        ModelDb.Inject(typeof(AugustinePromiseWax));
        ModelDb.Inject(typeof(KantUniversalization));
        ModelDb.Inject(typeof(AquinasBridgeNotice));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. From Augustine B (Wax) & Augustine C (Division Seal):
        //    - Luther Page B -> swaps to LutherCrossedSignature, Act 3 fixed opens KantUniversalization (NOT Aquinas).
        //    - Luther Page C / D -> keeps original relic, Act 3 fixed opens AquinasBridgeNotice (NOT Kant).
        foreach (bool fromWax in new[] { true, false })
        foreach (string branch in new[] { "real_vow", "keep_sig", "farewell" })
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object aug = Call("AugustinePromiseState", "CreateRedesigned", $"AUGUSTINE_PROMISE:{run.Rng.Seed}:2")!;
            string augFirst = fromWax ? "StampPublicGuarantee" : "JoinBarbicanLabor";
            string augSecond = fromWax ? "ConfirmPublicGuarantee" : "ConfirmSharedLabor";
            Check((bool)Call("AugustinePromiseFlow", "TryPrepare", aug, Enum.Parse(T("AugustinePromiseAction"), augFirst))!
                && (bool)Call("AugustinePromiseFlow", "TryCommitPending", aug, journey, graph)!
                && (bool)Call("AugustinePromiseFlow", "TryPrepare", aug, Enum.Parse(T("AugustinePromiseAction"), augSecond))!
                && (bool)Call("AugustinePromiseFlow", "TryCommitPending", aug, journey, graph)!,
                "Augustine predecessor commits cleanly.");
            Put(shared, "AugustinePromise", aug);

            var relics = (List<RelicModel>)fixture.Player.Relics;
            if (fromWax)
            {
                var wax = (AugustinePromiseWax)ModelDb.Relic<AugustinePromiseWax>().ToMutable();
                wax.Owner = fixture.Player;
                relics.Clear();
                relics.Add(wax);
            }

            SetPoolSelector(total => total - 1);
            Check(run.Act.PullNextEvent(run) is LutherSignedCare,
                $"Act 2 '?' after Augustine {(fromWax ? "B" : "C")} must draw LutherSignedCare.");
            SetPoolSelector(null);

            object luther = Get(shared, "LutherSignedCare");
            Check((bool)Get(luther, "IsRedesigned"), "Luther state must be Version 2 redesigned.");
            string firstAct = branch switch
            {
                "real_vow" => "SmashPlacards",
                "keep_sig" => "KeepGuaranteeName",
                _ => "LeavePlacardsUnchanged",
            };
            string secondAct = branch switch
            {
                "real_vow" => "EstablishRealVow",
                "keep_sig" => "ConfirmKeepSignature",
                _ => "BidFarewell",
            };
            Check((bool)Call("LutherSignedCareFlow", "TryPrepare", luther, Enum.Parse(T("LutherSignedCareAction"), firstAct))!
                && (bool)Call("LutherSignedCareFlow", "TryCommitPending", luther, journey, aug, graph)!
                && (bool)Call("LutherSignedCareFlow", "TryPrepare", luther, Enum.Parse(T("LutherSignedCareAction"), secondAct))!
                && (bool)Call("LutherSignedCareFlow", "TryCommitPending", luther, journey, aug, graph)!,
                $"Luther branch {branch} commits cleanly.");

            if (branch == "real_vow")
            {
                var sig = (LutherCrossedSignature)ModelDb.Relic<LutherCrossedSignature>().ToMutable();
                sig.Owner = fixture.Player;
                relics.Clear();
                relics.Add(sig);
            }

            // Act 3 fixed handover
            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!,
                $"Act 3 fixed after Luther {branch} must open a room.");
            if (branch == "real_vow")
            {
                Check(prepAct3[1] is EventRoom { CanonicalEvent: KantUniversalization },
                    "Luther Page B (Crossed Signature) must hand Act 3 fixed to KantUniversalization.");
            }
            else
            {
                Check(prepAct3[1] is EventRoom { CanonicalEvent: AquinasBridgeNotice },
                    $"Luther {branch} must return Act 3 fixed to AquinasBridgeNotice.");
            }
        }

        // 2. LutherCrossedSignature native combat check:
        //    - Choosing 1 card in hand -> exhausts it, +1 Energy, draw 1 card
        //    - Skipping selection -> 0 exhaust, +0 Energy, +0 Draw
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var sig = (LutherCrossedSignature)ModelDb.Relic<LutherCrossedSignature>().ToMutable();
            sig.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(sig);
            await combatFixture.Begin();
            await sig.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel strike = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel defend = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel draw1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            combatFixture.PlayerState.Hand.AddInternal(strike, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(defend, silent: true);
            combatFixture.PlayerState.DrawPile.AddInternal(draw1, silent: true);

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            MethodInfo handleTurnStart = typeof(LutherCrossedSignature).GetMethod("HandleTurnStartAsync", Methods)!;

            // Turn 1: choose Strike to exhaust -> exhausted, +1 Energy, draw 1 card
            int energy0 = combatFixture.PlayerState.Energy;
            int exhaust0 = combatFixture.PlayerState.ExhaustPile.Cards.Count;
            await (Task)handleTurnStart.Invoke(sig, [ctx, strike, false])!;
            Check(combatFixture.PlayerState.ExhaustPile.Cards.Contains(strike)
                && combatFixture.PlayerState.ExhaustPile.Cards.Count == exhaust0 + 1,
                "Chosen card must be exhausted.");
            Check(combatFixture.PlayerState.Energy == energy0 + 1,
                "Exhausting a card must grant +1 Energy.");
            Check(combatFixture.PlayerState.Hand.Cards.Contains(draw1),
                "Exhausting a card must draw 1 card.");

            // Turn 2: skip selection -> 0 exhaust, +0 Energy, +0 Draw
            await sig.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            int energy1 = combatFixture.PlayerState.Energy;
            int exhaust1 = combatFixture.PlayerState.ExhaustPile.Cards.Count;
            int hand1 = combatFixture.PlayerState.Hand.Cards.Count;
            await (Task)handleTurnStart.Invoke(sig, [ctx, null, true])!;
            Check(combatFixture.PlayerState.Energy == energy1
                && combatFixture.PlayerState.ExhaustPile.Cards.Count == exhaust1
                && combatFixture.PlayerState.Hand.Cards.Count == hand1,
                "Skipping optional exhaust must grant 0 Energy and 0 Draw.");
        }
    }

    private static async Task CheckHobbesAndMasterKeyAsync()
    {
        ModelDb.Inject(typeof(HobbesAuthorizedSovereignty));
        ModelDb.Inject(typeof(HobbesNightWatchMasterKey));
        ModelDb.Inject(typeof(AristotleRotationLedger));

        // 1. HobbesNightWatchMasterKey native combat checks:
        //    - 1st Attack with 0 other hand cards -> +0 damage, ShouldBypassBlock true
        //    - 1st Attack with 3 other hand cards -> +18 damage, ShouldBypassBlock true
        //    - 2nd Attack -> +0 damage, ShouldBypassBlock false
        //    - 0 cards played -> ShouldFlush true, +0 Block
        //    - 1 card played -> ShouldFlush false (retains hand!), +15 Block
        //    - 2 cards played -> ShouldFlush true, +0 Block
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var key = (HobbesNightWatchMasterKey)ModelDb.Relic<HobbesNightWatchMasterKey>().ToMutable();
            key.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(key);
            await combatFixture.Begin();
            await key.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel atk1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel atk2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel d1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel d2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel d3 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            var enemy = combatFixture.Combat.Enemies[0];
            CardPlay MakePlay(CardModel c) => new()
            {
                Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = enemy,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };

            // 0 cards played -> ShouldFlush true, BeforeFlush gives +0 Block
            int block0 = combatFixture.Player.Creature.Block;
            Check(key.ShouldFlush(combatFixture.Player), "0 cards played must NOT retain hand.");
            await key.BeforeFlush(ctx, combatFixture.Player);
            Check(combatFixture.Player.Creature.Block == block0, "0 cards played must grant 0 end-turn Block.");

            // Only atk1 in hand (0 other cards) -> +0 damage, ShouldBypassBlock true
            combatFixture.PlayerState.Hand.AddInternal(atk1, silent: true);
            Check(key.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk1, null) == 0m,
                "First Attack with 0 other hand cards must add 0 damage.");
            MethodInfo bypassMethod = typeof(HobbesNightWatchMasterKey).GetMethod("ShouldBypassBlock", Methods)!;
            Check((bool)bypassMethod.Invoke(key, [atk1, null])!, "First Attack must bypass target Block.");

            // Add 3 other cards -> +18 damage!
            combatFixture.PlayerState.Hand.AddInternal(d1, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(d2, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(d3, silent: true);
            Check(key.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk1, null) == 18m,
                "First Attack with 3 other hand cards must add +18 damage.");

            // Play 1st Attack (1 card played total):
            CardPlay p1 = MakePlay(atk1);
            await key.BeforeCardPlayed(p1);
            await key.AfterCardPlayed(ctx, p1);
            Check(key.ModifyDamageAdditive(enemy, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, combatFixture.Player.Creature, atk2, null) == 0m,
                "Second Attack in same turn must add 0 damage.");
            Check(!(bool)bypassMethod.Invoke(key, [atk2, null])!, "Second Attack must NOT bypass target Block.");

            // Exactly 1 card played -> ShouldFlush false (retain all hand!) & BeforeFlush grants +15 Block!
            Check(!key.ShouldFlush(combatFixture.Player), "Exactly 1 card played must retain entire hand.");
            int blockBeforeEnd = combatFixture.Player.Creature.Block;
            await key.BeforeFlush(ctx, combatFixture.Player);
            Check(combatFixture.Player.Creature.Block == blockBeforeEnd + 15,
                "Exactly 1 card played must grant 15 Block at turn end.");

            // Turn 2: play 2 cards -> ShouldFlush true, +0 Block!
            await key.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            await key.AfterCardPlayed(ctx, MakePlay(d1));
            await key.AfterCardPlayed(ctx, MakePlay(atk2));
            Check(key.ShouldFlush(combatFixture.Player), "Playing 2 cards must NOT retain hand.");
            int blockT2 = combatFixture.Player.Creature.Block;
            await key.BeforeFlush(ctx, combatFixture.Player);
            Check(combatFixture.Player.Creature.Block == blockT2, "Playing 2 cards must grant 0 end-turn Block.");
        }
    }

    private static async Task CheckArendtAndBlankSeatAsync()
    {
        ModelDb.Inject(typeof(ArendtBeginning));
        ModelDb.Inject(typeof(ArendtBlankSeat));
        ModelDb.Inject(typeof(MillFurnaceOrderStub));
        ModelDb.Inject(typeof(RousseauUncarvedStone));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Both Act 3 fixed openings (Mill-Smith + MillFurnaceOrderStub, and Foucault + RousseauUncarvedStone)
        foreach (bool foucault in new[] { false, true })
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 2, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            if (foucault)
            {
                var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
                stone.Owner = fixture.Player;
                relics.Add(stone);
                ((HashSet<string>)Get(journey, "CompletedEdgeIds")).Add("WESTERN_EDGE_181");
            }
            else
            {
                var stub = (MillFurnaceOrderStub)ModelDb.Relic<MillFurnaceOrderStub>().ToMutable();
                stub.Owner = fixture.Player;
                relics.Add(stub);
                object mill = Call("MillHarmState", "CreateRedesignedAt", $"MILL_HARM:{run.Rng.Seed}:2", 2, "WESTERN_EDGE_055", "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE", "ADAM_SMITH__FREEDOM_AND_INSTITUTIONS__CORE")!;
                Put(mill, "Stage", Enum.Parse(T("MillHarmStage"), "PublicAction"));
                Put(mill, "Closed", true);
                var millActions = (System.Collections.IList)Get(mill, "ConfirmedActions");
                millActions.Add(Enum.Parse(T("MillHarmAction"), "OpenPublicAction"));
                millActions.Add(Enum.Parse(T("MillHarmAction"), "ConfirmPublicAction"));
                Put(shared, "MillHarm", mill);
            }

            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!
                && prepAct3[1] is EventRoom { CanonicalEvent: ArendtBeginning },
                $"Act 3 fixed must open ArendtBeginning ({(foucault ? "Foucault" : "MillSmith")}).");
            object arendt = Get(shared, "ArendtBeginning");
            Check((bool)Get(arendt, "IsRedesigned")
                && Get(arendt, "OpeningSource").ToString() == (foucault ? "Foucault" : "MillSmith"),
                "Arendt must record exact redesigned opening source.");
        }

        // 2. ArendtBlankSeat native combat check:
        //    - Strike + Strike+ (same name, different upgrade) + Defend -> only 2 distinct names, NO 3rd reward
        //    - 3rd distinct card (Bash) -> +1 Energy, draw 2, +10 Block
        //    - 5th distinct card -> upgrades all upgradable cards in hand for this combat
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var seat = (ArendtBlankSeat)ModelDb.Relic<ArendtBlankSeat>().ToMutable();
            seat.Owner = combatFixture.Player;
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(seat);
            await combatFixture.Begin();
            await seat.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.PommelStrike));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.ShrugItOff));

            CardModel MakeCard(Type cardType) => combatFixture.Combat.CreateCard(
                ModelDb.GetById<CardModel>(ModelDb.GetId(cardType)), combatFixture.Player);

            CardModel c1 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            CardModel c1Up = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            MegaCrit.Sts2.Core.Commands.CardCmd.Upgrade(c1Up);
            CardModel c2 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel c3 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash));
            CardModel c4 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.PommelStrike));
            CardModel c5 = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.ShrugItOff));
            CardModel handCardA = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            CardModel handCardB = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel drawA = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
            CardModel drawB = MakeCard(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            combatFixture.PlayerState.Hand.AddInternal(handCardA, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(handCardB, silent: true);
            combatFixture.PlayerState.DrawPile.AddInternal(drawA, silent: true);
            combatFixture.PlayerState.DrawPile.AddInternal(drawB, silent: true);

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            CardPlay MakePlay(CardModel c) => new()
            {
                Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = null,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };

            int e0 = combatFixture.PlayerState.Energy;
            int b0 = combatFixture.Player.Creature.Block;
            int h0 = combatFixture.PlayerState.Hand.Cards.Count;

            await seat.AfterCardPlayed(ctx, MakePlay(c1));
            await seat.AfterCardPlayed(ctx, MakePlay(c1Up)); // same name, upgraded -> must NOT count as 2nd!
            await seat.AfterCardPlayed(ctx, MakePlay(c2));   // 2nd distinct
            Check(combatFixture.PlayerState.Energy == e0 && combatFixture.Player.Creature.Block == b0
                && combatFixture.PlayerState.Hand.Cards.Count == h0,
                "Strike + Strike+ + Defend is only 2 distinct names; must NOT trigger 3rd-card reward.");

            // 3rd distinct card -> +1 Energy, draw 2, +10 Block
            await seat.AfterCardPlayed(ctx, MakePlay(c3));
            Check(combatFixture.PlayerState.Energy == e0 + 1
                && combatFixture.Player.Creature.Block == b0 + 10
                && combatFixture.PlayerState.Hand.Cards.Count == h0 + 2,
                "3rd distinct card must grant +1 Energy, draw 2 cards, and gain 10 Block.");

            // 4th distinct card -> no hand upgrade yet
            await seat.AfterCardPlayed(ctx, MakePlay(c4));
            Check(!handCardA.IsUpgraded && !handCardB.IsUpgraded,
                "4th distinct card must NOT upgrade hand yet.");

            // 5th distinct card -> upgrades all cards in hand for this combat!
            await seat.AfterCardPlayed(ctx, MakePlay(c5));
            Check(handCardA.IsUpgraded && handCardB.IsUpgraded,
                "5th distinct card must upgrade all upgradable cards in hand for this combat.");
        }
    }

    private static async Task CheckSpinozaClearLensAsync()
    {
        ModelDb.Inject(typeof(SpinozaClearLens));
        var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
            .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
        var combatFixture = (NativeRuntimeFixture)tuple[0]!;
        var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
        var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
        Set(turn, "IsInProgress", true);
        Set(CombatManager.Instance, "_turnState", turn);
        var lens = (SpinozaClearLens)ModelDb.Relic<SpinozaClearLens>().ToMutable();
        lens.Owner = combatFixture.Player;
        var relics = (List<RelicModel>)combatFixture.Player.Relics;
        relics.Clear();
        relics.Add(lens);
        await combatFixture.Begin();
        await lens.BeforeCombatStart();

        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
        CardModel s1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
        CardModel d1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
        CardModel alreadyUp = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
        MegaCrit.Sts2.Core.Commands.CardCmd.Upgrade(alreadyUp);
        int alreadyUpLevel = alreadyUp.CurrentUpgradeLevel;
        CardModel unupgradedPlay = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
        CardModel draw1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
        CardModel draw2 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
        combatFixture.PlayerState.Hand.AddInternal(s1, silent: true);
        combatFixture.PlayerState.Hand.AddInternal(d1, silent: true);
        combatFixture.PlayerState.Hand.AddInternal(alreadyUp, silent: true);
        combatFixture.PlayerState.DrawPile.AddInternal(draw1, silent: true);
        combatFixture.PlayerState.DrawPile.AddInternal(draw2, silent: true);

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
        CardPlay MakePlay(CardModel c) => new()
        {
            Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = null,
            ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
            Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
        };

        // Turn 1 start upgrades entire hand in combat without double-upgrading alreadyUp
        await lens.AfterPlayerTurnStart(ctx, combatFixture.Player);
        Check(s1.IsUpgraded && d1.IsUpgraded && alreadyUp.CurrentUpgradeLevel == alreadyUpLevel,
            "SpinozaClearLens must upgrade all upgradable cards in hand without re-upgrading already upgraded cards.");

        int e0 = combatFixture.PlayerState.Energy;
        int b0 = combatFixture.Player.Creature.Block;
        int h0 = combatFixture.PlayerState.Hand.Cards.Count;

        // Unupgraded play -> no reward
        await lens.AfterCardPlayed(ctx, MakePlay(unupgradedPlay));
        Check(combatFixture.PlayerState.Energy == e0 && combatFixture.Player.Creature.Block == b0
            && combatFixture.PlayerState.Hand.Cards.Count == h0,
            "Unupgraded play must NOT trigger SpinozaClearLens.");

        // 1st upgraded play -> +1 Energy, draw 2, +8 Block
        await lens.AfterCardPlayed(ctx, MakePlay(s1));
        Check(combatFixture.PlayerState.Energy == e0 + 1
            && combatFixture.Player.Creature.Block == b0 + 8
            && combatFixture.PlayerState.Hand.Cards.Count == h0 + 2,
            "1st upgraded play must grant +1 Energy, draw 2 cards, and gain 8 Block.");

        // 2nd upgraded play -> no duplicate reward
        int e1 = combatFixture.PlayerState.Energy;
        int b1 = combatFixture.Player.Creature.Block;
        int h1 = combatFixture.PlayerState.Hand.Cards.Count;
        await lens.AfterCardPlayed(ctx, MakePlay(d1));
        Check(combatFixture.PlayerState.Energy == e1 && combatFixture.Player.Creature.Block == b1
            && combatFixture.PlayerState.Hand.Cards.Count == h1,
            "2nd upgraded play in same turn must NOT retrigger SpinozaClearLens.");
    }

    private static async Task CheckKantAndCityGateRuleAsync()
    {
        ModelDb.Inject(typeof(KantUniversalization));
        ModelDb.Inject(typeof(KantCityGateRule));
        ModelDb.Inject(typeof(MontesquieuThreeCabinetCharter));
        ModelDb.Inject(typeof(RawlsPosition));
        object graph = Call("WesternRouteGraph", "LoadEmbedded")!;

        // 1. Act 1 early Montesquieu (Interlock) -> Act 2 fixed Kant (Act2GateRule) -> B/C opens Act 3 fixed Rawls, D does NOT.
        foreach (bool accept in new[] { true, false })
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), 1, 2);
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object journey = Get(shared, "WesternJourney");
            object mEarly = Call("MontesquieuBalanceState", "CreateActOneQuestion", "MONTESQUIEU_BALANCE:KANT:1")!;
            Check((bool)Call("MontesquieuBalanceFlow", "TryPrepare", mEarly, Enum.Parse(T("MontesquieuBalanceAction"), "BalanceFactions"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mEarly, journey, graph)!
                && (bool)Call("MontesquieuBalanceFlow", "TryPrepare", mEarly, Enum.Parse(T("MontesquieuBalanceAction"), "Leave"))!
                && (bool)Call("MontesquieuBalanceFlow", "TryCommitPending", mEarly, journey, graph)!,
                "Early Montesquieu commits cleanly.");
            Put(shared, "MontesquieuBalance", mEarly);

            var charter = (MontesquieuThreeCabinetCharter)ModelDb.Relic<MontesquieuThreeCabinetCharter>().ToMutable();
            charter.Owner = fixture.Player;
            Put(charter, "CharterVariantPayload", "interlock");
            var relics = (List<RelicModel>)fixture.Player.Relics;
            relics.Clear();
            relics.Add(charter);

            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct2 = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", prepAct2)!
                && prepAct2[1] is EventRoom { CanonicalEvent: KantUniversalization },
                "Act 2 fixed after early Montesquieu Interlock must open KantUniversalization.");
            object kant = Get(shared, "KantUniversalization");
            Check((bool)Get(kant, "IsRedesigned") && Get(kant, "EntryKind").ToString() == "Act2GateRule",
                "Kant Act 2 must use Act2GateRule redesigned entry.");

            string first = accept ? "ChooseWeighBranch" : "ChooseDeclineBranch";
            string second = accept ? "ConfirmWeighRule" : "BidFarewellRedesigned";
            Check((bool)Call("KantUniversalizationFlow", "TryPrepare", kant, Enum.Parse(T("KantUniversalizationAction"), first))!
                && (bool)Call("KantUniversalizationFlow", "TryCommitPending", kant, journey, graph)!
                && (bool)Call("KantUniversalizationFlow", "TryPrepare", kant, Enum.Parse(T("KantUniversalizationAction"), second))!
                && (bool)Call("KantUniversalizationFlow", "TryCommitPending", kant, journey, graph)!,
                "Kant Act 2 commits cleanly.");
            if (accept)
            {
                var rule = (KantCityGateRule)ModelDb.Relic<KantCityGateRule>().ToMutable();
                rule.Owner = fixture.Player;
                rule.RuleVariantPayload = "weigh";
                relics.Clear();
                relics.Add(rule);
            }

            Set(run, "_currentActIndex", 2);
            Set(run, "_currentRooms", new List<AbstractRoom>());
            object?[] prepAct3 = [run, null];
            bool openedAct3 = (bool)Call("ActFixedEntryHost", "TryPrepare", prepAct3)!;
            if (accept)
                Check(openedAct3 && prepAct3[1] is EventRoom { CanonicalEvent: RawlsPosition },
                    "Act 2 Kant accept + KantCityGateRule must open RawlsPosition at Act 3 fixed.");
            else
                Check(!openedAct3 || prepAct3[1] is not EventRoom { CanonicalEvent: RawlsPosition },
                    "Act 2 Kant decline must NOT open RawlsPosition at Act 3 fixed.");
        }

        // 2. KantCityGateRule (Weigh) native combat check:
        //    - Turn start +1 Energy
        //    - Immune to WeakPower & FrailPower
        //    - Same-cost consecutive plays draw 1 up to 2 times per turn
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var weigh = (KantCityGateRule)ModelDb.Relic<KantCityGateRule>().ToMutable();
            weigh.Owner = combatFixture.Player;
            weigh.RuleVariantPayload = "weigh";
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(weigh);
            await combatFixture.Begin();
            await weigh.BeforeCombatStart();

            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.WeakPower));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.FrailPower));
            ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();

            // Turn start +1 Energy
            int e0 = combatFixture.PlayerState.Energy;
            await weigh.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Energy == e0 + 1, "KantCityGateRule (Weigh) must grant +1 Energy at turn start.");

            // Immune to Weak and Frail
            Check(weigh.TryModifyPowerAmountReceived(ModelDb.Power<MegaCrit.Sts2.Core.Models.Powers.WeakPower>(),
                    combatFixture.Player.Creature, 2m, null, out decimal weakMod) && weakMod == 0m,
                "KantCityGateRule (Weigh) must grant immunity to Weak.");
            Check(weigh.TryModifyPowerAmountReceived(ModelDb.Power<MegaCrit.Sts2.Core.Models.Powers.FrailPower>(),
                    combatFixture.Player.Creature, 2m, null, out decimal frailMod) && frailMod == 0m,
                "KantCityGateRule (Weigh) must grant immunity to Frail.");

            // Consecutive same-cost draws capped at 2 per turn
            for (int i = 0; i < 4; i++)
            {
                CardModel dc = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
                combatFixture.PlayerState.DrawPile.AddInternal(dc, silent: true);
            }
            CardPlay MakeCostPlay(int cost) => new()
            {
                Player = combatFixture.Player,
                Card = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player),
                IsAutoPlay = false, Target = null, ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = cost, EnergyValue = cost, StarsSpent = 0, StarValue = 0 },
            };
            int h0 = combatFixture.PlayerState.Hand.Cards.Count;
            await weigh.AfterCardPlayed(ctx, MakeCostPlay(1)); // 1st -> 0
            Check(combatFixture.PlayerState.Hand.Cards.Count == h0, "1st play draws 0.");
            await weigh.AfterCardPlayed(ctx, MakeCostPlay(1)); // 2nd same -> +1 (1/2)
            Check(combatFixture.PlayerState.Hand.Cards.Count == h0 + 1, "2nd same-cost play draws 1.");
            await weigh.AfterCardPlayed(ctx, MakeCostPlay(1)); // 3rd same -> +1 (2/2)
            Check(combatFixture.PlayerState.Hand.Cards.Count == h0 + 2, "3rd same-cost play draws 1 (cap 2).");
            await weigh.AfterCardPlayed(ctx, MakeCostPlay(1)); // 4th same -> 0 (capped!)
            Check(combatFixture.PlayerState.Hand.Cards.Count == h0 + 2, "4th same-cost play must be capped at 2 draws/turn.");
        }
    }

    private static async Task CheckAquinasAndSideGateKeyAsync()
    {
        ModelDb.Inject(typeof(AquinasSideGateKey));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.TrueGrit));

        // 1. PublicRevision (公开修订): normal Skill -> +1 Energy & draw 1; Exhaust Skill -> upgraded copy shuffled into DrawPile (no energy/draw).
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var key = (AquinasSideGateKey)ModelDb.Relic<AquinasSideGateKey>().ToMutable();
            key.Owner = combatFixture.Player;
            key.KeyVariantPayload = "public_revision";
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(key);
            await combatFixture.Begin();
            await key.BeforeCombatStart();

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            CardModel normalSkill = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel exhaustSkill = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            exhaustSkill.AddKeyword(CardKeyword.Exhaust);
            CardModel draw1 = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            combatFixture.PlayerState.DrawPile.AddInternal(draw1, silent: true);

            CardPlay MakePlay(CardModel c) => new()
            {
                Player = combatFixture.Player, Card = c, IsAutoPlay = false, Target = null,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };

            // Turn 1: normal Skill -> +1 Energy, draw 1
            int e0 = combatFixture.PlayerState.Energy;
            int h0 = combatFixture.PlayerState.Hand.Cards.Count;
            await key.AfterCardPlayed(ctx, MakePlay(normalSkill));
            Check(combatFixture.PlayerState.Energy == e0 + 1 && combatFixture.PlayerState.Hand.Cards.Count == h0 + 1,
                "PublicRevision normal first Skill must grant +1 Energy and draw 1.");

            // Turn 2: Exhaust Skill -> +0 Energy, +0 Draw, upgraded copy shuffled into DrawPile!
            await key.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            int e1 = combatFixture.PlayerState.Energy;
            int h1 = combatFixture.PlayerState.Hand.Cards.Count;
            int d1 = combatFixture.PlayerState.DrawPile.Cards.Count;
            await key.AfterCardPlayed(ctx, MakePlay(exhaustSkill));
            Check(combatFixture.PlayerState.Energy == e1 && combatFixture.PlayerState.Hand.Cards.Count == h1,
                "PublicRevision Exhaust Skill must NOT grant Energy or Draw.");
            Check(combatFixture.PlayerState.DrawPile.Cards.Count == d1 + 1
                && combatFixture.PlayerState.DrawPile.Cards.Any(c => c.IsUpgraded && c.Id == exhaustSkill.Id),
                "PublicRevision Exhaust Skill must shuffle an upgraded copy into DrawPile.");
        }

        // 2. OneTimeException (仅此一次): combat start +1 Energy & draw 2; first Attack per turn retrieves from Discard/Exhaust with -1 cost this turn (max 3/combat).
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Methods)!
                .Invoke(null, [typeof(PlatoCivicSeal), 1])!;
            var combatFixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, combatFixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var key = (AquinasSideGateKey)ModelDb.Relic<AquinasSideGateKey>().ToMutable();
            key.Owner = combatFixture.Player;
            key.KeyVariantPayload = "one_time";
            var relics = (List<RelicModel>)combatFixture.Player.Relics;
            relics.Clear();
            relics.Add(key);
            await combatFixture.Begin();
            await key.BeforeCombatStart();

            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();
            for (int i = 0; i < 3; i++)
                combatFixture.PlayerState.DrawPile.AddInternal(combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player), silent: true);

            // Combat opening: +1 Energy & draw 2
            int e0 = combatFixture.PlayerState.Energy;
            int h0 = combatFixture.PlayerState.Hand.Cards.Count;
            await key.AfterPlayerTurnStart(ctx, combatFixture.Player);
            Check(combatFixture.PlayerState.Energy == e0 + 1 && combatFixture.PlayerState.Hand.Cards.Count == h0 + 2,
                "OneTimeException combat opening must grant +1 Energy and draw 2.");

            // Retrieve up to 3 times across 3 turns (from Discard & Exhaust), 4th blocked!
            MethodInfo retrieveMethod = typeof(AquinasSideGateKey).GetMethod("HandleOneTimeFirstAttackAsync", Methods)!;
            CardModel atk = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardPlay MakeAtkPlay() => new()
            {
                Player = combatFixture.Player, Card = atk, IsAutoPlay = false, Target = null,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
            };

            CardModel fromDiscard = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel fromExhaust = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            CardModel thirdCard = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel fourthCard = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), combatFixture.Player);
            combatFixture.PlayerState.DiscardPile.AddInternal(fromDiscard, silent: true);
            combatFixture.PlayerState.ExhaustPile.AddInternal(fromExhaust, silent: true);
            combatFixture.PlayerState.DiscardPile.AddInternal(thirdCard, silent: true);
            combatFixture.PlayerState.DiscardPile.AddInternal(fourthCard, silent: true);

            // Turn 1: retrieve from DiscardPile, cost -1 this turn
            Check(await (Task<bool>)retrieveMethod.Invoke(key, [ctx, MakeAtkPlay(), fromDiscard, false])!,
                "1st retrieve from DiscardPile must succeed.");
            Check(combatFixture.PlayerState.Hand.Cards.Contains(fromDiscard)
                && key.TryModifyEnergyCostInCombat(fromDiscard, 2m, out decimal discCost) && discCost == 1m,
                "Retrieved card must enter hand with -1 cost this turn.");

            // Turn 2: discount cleared on fromDiscard, retrieve from ExhaustPile (2/3)
            await key.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(!key.TryModifyEnergyCostInCombat(fromDiscard, 2m, out _), "Discount must clear on next turn.");
            Check(await (Task<bool>)retrieveMethod.Invoke(key, [ctx, MakeAtkPlay(), fromExhaust, false])!,
                "2nd retrieve from ExhaustPile must succeed.");

            // Turn 3: 3rd retrieve (3/3)
            await key.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(await (Task<bool>)retrieveMethod.Invoke(key, [ctx, MakeAtkPlay(), thirdCard, false])!,
                "3rd retrieve must succeed.");

            // Turn 4: 4th retrieve blocked by 3/combat cap!
            await key.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(!await (Task<bool>)retrieveMethod.Invoke(key, [ctx, MakeAtkPlay(), fourthCard, false])!,
                "4th retrieve in same combat must be blocked by 3-use cap.");
        }
    }

    private static NativeRuntimeFixture NewCombatFixture()
    {
        var (f, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), actIndex: 0, vanillaCount: 1, seed: "combat-check", inCombat: true);
        var room = (CombatRoom)RuntimeHelpers.GetUninitializedObject(typeof(CombatRoom));
        Set(run, "_currentRooms", new List<AbstractRoom> { room });
        Set(CombatManager.Instance, "History", new MegaCrit.Sts2.Core.Combat.History.CombatHistory());
        Set(RunManager.Instance, "State", null);
        return f;
    }

    private static async Task CheckRawlsAndVeilClothAsync()
    {
        ModelDb.Inject(typeof(KantCityGateRule));
        ModelDb.Inject(typeof(SocratesBalanceWeight));
        ModelDb.Inject(typeof(MontesquieuThreeCabinetCharter));
        ModelDb.Inject(typeof(RawlsVeilCloth));
        ModelDb.Inject(typeof(RawlsPosition));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Whirlwind));

        IDisposable? fixedScopeLease = null;
        void SetFixedScope(bool active)
        {
            if (active) fixedScopeLease ??= (IDisposable?)Call("FixedEntryScope", "Begin");
            else { fixedScopeLease?.Dispose(); fixedScopeLease = null; }
        }

        // 1. Kant Act 2 Weigh + KantCityGateRule -> Act 3 fixed Rawls (KantInstitutions opening)
        //    Page A -> Page B -> GuaranteeMinimum swaps KantCityGateRule -> RawlsVeilCloth.
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), actIndex: 2, vanillaCount: 1, seed: "231001");
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            KantCityGateRule gateRule = (KantCityGateRule)ModelDb.Relic<KantCityGateRule>().ToMutable();
            Put(gateRule, "RuleVariantPayload", "weigh");
            Put(gateRule, "Owner", fixture.Player);
            Set(fixture.Player, "_relics", new List<RelicModel> { gateRule });

            object kantState = Call("KantUniversalizationState", "CreateRedesigned",
                $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:2", Enum.Parse(T("KantRedesignedEntryKind"), "Act2GateRule"))!;
            Call("KantUniversalizationFlow", "Apply", kantState, Enum.Parse(T("KantUniversalizationAction"), "ChooseWeighBranch"));
            Call("KantUniversalizationFlow", "Apply", kantState, Enum.Parse(T("KantUniversalizationAction"), "ConfirmWeighRule"));
            Put(shared, "KantUniversalization", kantState);

            SetFixedScope(true);
            try
            {
                EventModel? picked = (EventModel?)Call("RawlsPositionPatch", "TrySelectNative", run);
                Check(picked is RawlsPosition, "Act 2 Kant Weigh + KantCityGateRule must open Act 3 fixed Rawls.");
                object rawlsState = Get(shared, "RawlsPosition")!;
                Check((bool)Get(rawlsState, "IsRedesigned")!
                    && Get(rawlsState, "OpeningSource")!.ToString() == "KantInstitutions"
                    && (string)Call("RawlsPositionFlow", "DescriptionKey", rawlsState)! == "BLIND_RATION_SACKS_KANT",
                    "Kant opening must create redesigned Rawls with BLIND_RATION_SACKS_KANT.");

                // Simulate B -> GuaranteeMinimum relic swap (idempotent on re-call)
                var rawlsEvent = (RawlsPosition)ModelDb.Event<RawlsPosition>().ToMutable();
                Set(rawlsEvent, "<Owner>k__BackingField", fixture.Player);
                var ensureMethod = typeof(RawlsPosition).GetMethod("EnsureVeilClothGrantedAsync", Methods)!;
                Check(await (Task<bool>)ensureMethod.Invoke(rawlsEvent, [rawlsState])!,
                    "EnsureVeilClothGrantedAsync must succeed on Kant route.");
                Check(fixture.Player.GetRelicById(ModelDb.GetId<RawlsVeilCloth>()) is not null
                    && fixture.Player.GetRelicById(ModelDb.GetId<KantCityGateRule>()) is null,
                    "GuaranteeMinimum must replace KantCityGateRule with RawlsVeilCloth.");
                Check(await (Task<bool>)ensureMethod.Invoke(rawlsEvent, [rawlsState])!
                    && fixture.Player.Relics.Count(r => r is RawlsVeilCloth) == 1,
                    "EnsureVeilClothGrantedAsync must be idempotent on reload.");
            }
            finally { SetFixedScope(false); }
        }

        // 2. Kant Act 2 Urgent + KantCityGateRule also opens Rawls; MontesquieuThreeCabinetCharter must NOT!
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), actIndex: 2, vanillaCount: 1, seed: "231002");
            object shared = ConfigurePlatoRoute(run, fixture, "CHECKS_AND_JUSTICE", "division");
            object kantState = Call("KantUniversalizationState", "CreateRedesigned",
                $"KANT_UNIVERSALIZATION:{run.Rng.Seed}:2", Enum.Parse(T("KantRedesignedEntryKind"), "Act2GateRule"))!;
            Call("KantUniversalizationFlow", "Apply", kantState, Enum.Parse(T("KantUniversalizationAction"), "ChooseUrgentBranch"));
            Call("KantUniversalizationFlow", "Apply", kantState, Enum.Parse(T("KantUniversalizationAction"), "ConfirmUrgentRule"));
            Put(shared, "KantUniversalization", kantState);

            // Wrong relic: MontesquieuThreeCabinetCharter must NOT open redesigned Rawls
            MontesquieuThreeCabinetCharter charter = (MontesquieuThreeCabinetCharter)ModelDb.Relic<MontesquieuThreeCabinetCharter>().ToMutable();
            Put(charter, "Owner", fixture.Player);
            Set(fixture.Player, "_relics", new List<RelicModel> { charter });

            SetFixedScope(true);
            try
            {
                Check(Call("RawlsPositionPatch", "TrySelectNative", run) is null,
                    "MontesquieuThreeCabinetCharter must not open redesigned Rawls without KantCityGateRule.");

                // Swap in Urgent KantCityGateRule -> opens Rawls!
                KantCityGateRule urgentRule = (KantCityGateRule)ModelDb.Relic<KantCityGateRule>().ToMutable();
                Put(urgentRule, "RuleVariantPayload", "urgent");
                Put(urgentRule, "Owner", fixture.Player);
                Set(fixture.Player, "_relics", new List<RelicModel> { urgentRule });
                EventModel? picked = (EventModel?)Call("RawlsPositionPatch", "TrySelectNative", run);
                Check(picked is RawlsPosition, "Act 2 Kant Urgent + KantCityGateRule must open Act 3 fixed Rawls.");
            }
            finally { SetFixedScope(false); }
        }

        // 3. Mill (from Bentham) + SocratesBalanceWeight -> Act 3 fixed Rawls (MillBentham opening)
        //    GuaranteeMinimum swaps SocratesBalanceWeight -> RawlsVeilCloth.
        {
            var (fixture, run, _, _, _) = BuildRun(typeof(PlatoCivicSeal), actIndex: 2, vanillaCount: 1, seed: "231003");
            object shared = ConfigurePlatoRoute(run, fixture, "CONSEQUENCE_AND_FREEDOM", "division");
            object journey = Get(shared, "WesternJourney")!;
            Put(journey, "CurrentNodeId", "JOHN_STUART_MILL__FREEDOM_AND_INSTITUTIONS__CORE");
            Put(journey, "LastFixedAct", 2);
            ((HashSet<string>)Get(journey, "CompletedEdgeIds")!).Add("WESTERN_EDGE_066");

            SocratesBalanceWeight weight = (SocratesBalanceWeight)ModelDb.Relic<SocratesBalanceWeight>().ToMutable();
            Put(weight, "Owner", fixture.Player);
            Set(fixture.Player, "_relics", new List<RelicModel> { weight });

            SetFixedScope(true);
            try
            {
                EventModel? picked = (EventModel?)Call("RawlsPositionPatch", "TrySelectNative", run);
                Check(picked is RawlsPosition, "Mill from Bentham + SocratesBalanceWeight must open Act 3 fixed Rawls.");
                object rawlsState = Get(shared, "RawlsPosition")!;
                Check((bool)Get(rawlsState, "IsRedesigned")!
                    && Get(rawlsState, "OpeningSource")!.ToString() == "MillBentham"
                    && (string)Call("RawlsPositionFlow", "DescriptionKey", rawlsState)! == "BLIND_RATION_SACKS_MILL",
                    "Mill opening must create redesigned Rawls with BLIND_RATION_SACKS_MILL.");

                var rawlsEvent = (RawlsPosition)ModelDb.Event<RawlsPosition>().ToMutable();
                Set(rawlsEvent, "<Owner>k__BackingField", fixture.Player);
                var ensureMethod = typeof(RawlsPosition).GetMethod("EnsureVeilClothGrantedAsync", Methods)!;
                Check(await (Task<bool>)ensureMethod.Invoke(rawlsEvent, [rawlsState])!,
                    "EnsureVeilClothGrantedAsync must succeed on Mill route.");
                Check(fixture.Player.GetRelicById(ModelDb.GetId<RawlsVeilCloth>()) is not null
                    && fixture.Player.GetRelicById(ModelDb.GetId<SocratesBalanceWeight>()) is null,
                    "GuaranteeMinimum on Mill route must replace SocratesBalanceWeight with RawlsVeilCloth.");
            }
            finally { SetFixedScope(false); }
        }

        // 4. RawlsVeilCloth native combat mechanics:
        //    skip, miss with same-name copy drawn (exact instance check) -> add to hand + 8 Block,
        //    hit non-X -> 0 cost on first play only -> consumed after AfterCardPlayed,
        //    hit X-cost -> no discount, and end-of-turn restores unplayed cost.
        {
            var combatFixture = NewCombatFixture();
            RawlsVeilCloth cloth = (RawlsVeilCloth)ModelDb.Relic<RawlsVeilCloth>().ToMutable();
            Put(cloth, "Owner", combatFixture.Player);
            Set(combatFixture.Player, "_relics", new List<RelicModel> { cloth });
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

            var designateMethod = typeof(RawlsVeilCloth).GetMethod("DesignateGuaranteeCardAsync", Methods)!;
            var resolveMethod = typeof(RawlsVeilCloth).GetMethod("ResolveGuaranteeAfterDrawAsync", Methods)!;
            async Task<string> ResolveNameAsync()
            {
                Task t = (Task)resolveMethod.Invoke(cloth, [ctx, combatFixture.Player])!;
                await t;
                return t.GetType().GetProperty("Result")!.GetValue(t)!.ToString()!;
            }

            await cloth.BeforeCombatStart();

            CardModel strikeA = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel strikeB = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), combatFixture.Player);
            CardModel bash = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), combatFixture.Player);
            CardModel whirlwind = combatFixture.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Whirlwind))), combatFixture.Player);

            // Turn 1: Skip designation -> no block, no card moved
            combatFixture.PlayerState.DrawPile.AddInternal(strikeA, silent: true);
            await cloth.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(await (Task<CardModel?>)designateMethod.Invoke(cloth, [ctx, combatFixture.Player, null, true])! is null,
                "Skipping designation must return null.");
            int blockBeforeSkip = combatFixture.Player.Creature.Block;
            string skipRes = await ResolveNameAsync();
            Check(skipRes == "None" && combatFixture.Player.Creature.Block == blockBeforeSkip,
                "Skipped turn must do nothing after draw.");

            // Turn 2: Designate strikeA; normal draw draws strikeB (same name, different instance!) -> MISS!
            // strikeA must be added to hand and player gains 8 Block.
            combatFixture.PlayerState.DrawPile.AddInternal(strikeB, silent: true);
            await cloth.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            CardModel? pickedA = await (Task<CardModel?>)designateMethod.Invoke(cloth, [ctx, combatFixture.Player, strikeA, false])!;
            Check(ReferenceEquals(pickedA, strikeA), "Designation must track exact strikeA instance.");
            // Simulate normal draw drawing strikeB (not strikeA)
            combatFixture.PlayerState.Hand.AddInternal(strikeB, silent: true);
            int blockBeforeMiss = combatFixture.Player.Creature.Block;
            string missRes = await ResolveNameAsync();
            Check(missRes == "MissAddToHandAndBlock",
                "Drawing same-name strikeB while strikeA stays in draw pile must count as a miss.");
            Check(combatFixture.PlayerState.Hand.Cards.Any(c => ReferenceEquals(c, strikeA)),
                "Missed designated strikeA must be added to hand.");
            Check(combatFixture.Player.Creature.Block == blockBeforeMiss + 8,
                $"Missed designated card must grant 8 Block (got {combatFixture.Player.Creature.Block - blockBeforeMiss}).");

            // Turn 3: Designate 2-cost Bash; normal draw draws Bash -> 0 cost on first play, restored after first play!
            combatFixture.PlayerState.DrawPile.AddInternal(bash, silent: true);
            await cloth.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(ReferenceEquals(await (Task<CardModel?>)designateMethod.Invoke(cloth, [ctx, combatFixture.Player, bash, false])!, bash),
                "Designation of Bash must succeed.");
            combatFixture.PlayerState.Hand.AddInternal(bash, silent: true);
            string hitRes = await ResolveNameAsync();
            Check(hitRes == "HitFreeFirstPlay",
                "Drawing designated non-X Bash must trigger HitFreeFirstPlay.");
            Check(cloth.TryModifyEnergyCostInCombat(bash, 2m, out decimal freeCost) && freeCost == 0m,
                "First play of designated Bash must have cost 0.");
            var bashPlay = new CardPlay
            {
                Card = bash,
                Player = combatFixture.Player,
                Target = combatFixture.Enemy,
                ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false,
                PlayIndex = 0,
                PlayCount = 1,
            };
            await cloth.AfterCardPlayed(ctx, bashPlay);
            Check(!cloth.TryModifyEnergyCostInCombat(bash, 2m, out _),
                "After playing designated Bash once, its 0-cost discount must be consumed.");

            // Turn 4: Designate X-cost Whirlwind; normal draw draws Whirlwind -> NO discount!
            combatFixture.PlayerState.DrawPile.AddInternal(whirlwind, silent: true);
            await cloth.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            Check(ReferenceEquals(await (Task<CardModel?>)designateMethod.Invoke(cloth, [ctx, combatFixture.Player, whirlwind, false])!, whirlwind),
                "Designation of X-cost Whirlwind must succeed.");
            combatFixture.PlayerState.Hand.AddInternal(whirlwind, silent: true);
            string xRes = await ResolveNameAsync();
            Check(xRes == "HitXCostNoDiscount" && !cloth.TryModifyEnergyCostInCombat(whirlwind, 0m, out _),
                "X-cost Whirlwind must be excluded from 0-cost discount.");

            // Turn 5: Designate Bash, draw it (0-cost armed), do NOT play it -> AfterSideTurnEnd restores cost!
            if (combatFixture.PlayerState.Hand.Cards.Contains(bash))
                combatFixture.PlayerState.Hand.RemoveInternal(bash, silent: true);
            if (!combatFixture.PlayerState.DrawPile.Cards.Contains(bash))
                combatFixture.PlayerState.DrawPile.AddInternal(bash, silent: true);
            await cloth.BeforeSideTurnStart(ctx, CombatSide.Player, [combatFixture.Player.Creature], combatFixture.Combat);
            await (Task<CardModel?>)designateMethod.Invoke(cloth, [ctx, combatFixture.Player, bash, false])!;
            combatFixture.PlayerState.DrawPile.RemoveInternal(bash, silent: true);
            combatFixture.PlayerState.Hand.AddInternal(bash, silent: true);
            await ResolveNameAsync();
            Check(cloth.TryModifyEnergyCostInCombat(bash, 2m, out decimal armedCost) && armedCost == 0m,
                "Bash must be 0-cost before turn ends.");
            await cloth.AfterSideTurnEnd(ctx, CombatSide.Player, [combatFixture.Player.Creature]);
            Check(!cloth.TryModifyEnergyCostInCombat(bash, 2m, out _),
                "Unplayed designated card's 0-cost must restore at end of turn.");
        }
    }

    private static async Task CheckDescartesThinkingLensFourVariantsAsync()
    {
        ModelDb.Inject(typeof(DescartesThinkingLens));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Dazed));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.PlatingPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.StretchPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.VigorPower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. Empirical (审实): attacking enemy -> 1st Skill -1 cost; non-attacking -> 1st Attack -1 cost + draw 1
        {
            var f = NewCombatFixture();
            var lens = (DescartesThinkingLens)ModelDb.Relic<DescartesThinkingLens>().ToMutable();
            Put(lens, "LensVariantPayload", "empirical");
            Put(lens, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { lens });
            await lens.BeforeCombatStart();

            CardModel skill = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel atk = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel drawCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);

            // Turn 1: No enemy intending to attack -> 1st Attack -1 cost + draw 1
            f.PlayerState.DrawPile.AddInternal(drawCard, silent: true);
            await lens.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await lens.AfterPlayerTurnStart(ctx, f.Player);
            Check(lens.TryModifyEnergyCostInCombat(atk, 1m, out decimal atkCost) && atkCost == 0m,
                "Empirical (no attack intent) must discount 1st Attack by 1.");
            Check(!lens.TryModifyEnergyCostInCombat(skill, 1m, out _),
                "Empirical (no attack intent) must not discount Skill.");
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await lens.AfterCardPlayed(ctx, new CardPlay
            {
                Card = atk, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Count == handBefore + 1,
                "Empirical (no attack intent) must draw 1 on 1st Attack.");
            Check(!lens.TryModifyEnergyCostInCombat(atk, 1m, out _),
                "Empirical discount must be consumed after 1st Attack.");
        }

        // 2. Legislation (立法): Combat start 3 Plating; first 2 consecutive same-cost cards -> 4 Stretch + 4 Vigor
        {
            var f = NewCombatFixture();
            var lens = (DescartesThinkingLens)ModelDb.Relic<DescartesThinkingLens>().ToMutable();
            Put(lens, "LensVariantPayload", "legislation");
            Put(lens, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { lens });
            await lens.BeforeCombatStart();
            await lens.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await lens.AfterPlayerTurnStart(ctx, f.Player);

            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 3,
                "Legislation must grant 3 Plating at combat start.");

            CardModel s1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel s2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel s3 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);

            CardPlay PlayOf(CardModel c, int cost) => new()
            {
                Card = c, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = cost, EnergyValue = cost, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            };

            await lens.AfterCardPlayed(ctx, PlayOf(s1, 1));
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 0,
                "Single card must not trigger Legislation.");
            await lens.AfterCardPlayed(ctx, PlayOf(s2, 1));
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 4
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 4,
                "Two consecutive same-cost cards must grant 4 Stretch and 4 Vigor.");
            await lens.AfterCardPlayed(ctx, PlayOf(s3, 1));
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 4,
                "Legislation consecutive reward must trigger only once per turn.");
        }

        // 3. Intuition (直观): BeforeHandDraw top-2 move-to-bottom + BeforeFlush Retain 1 hand card
        {
            var f = NewCombatFixture();
            var lens = (DescartesThinkingLens)ModelDb.Relic<DescartesThinkingLens>().ToMutable();
            Put(lens, "LensVariantPayload", "intuition");
            Put(lens, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { lens });
            await lens.BeforeCombatStart();
            await lens.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel top1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel top2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel bottom = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DrawPile.AddInternal(top1, silent: true);
            f.PlayerState.DrawPile.AddInternal(top2, silent: true);
            f.PlayerState.DrawPile.AddInternal(bottom, silent: true);

            var topMethod = typeof(DescartesThinkingLens).GetMethod("HandleIntuitionTopTwoAsync", Methods)!;
            CardModel? moved = await (Task<CardModel?>)topMethod.Invoke(lens, [ctx, f.Player, top1, false])!;
            Check(ReferenceEquals(moved, top1) && ReferenceEquals(f.PlayerState.DrawPile.Cards.Last(), top1),
                "Intuition must move selected top-2 card to bottom of draw pile.");

            CardModel handCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(handCard, silent: true);
            var retainMethod = typeof(DescartesThinkingLens).GetMethod("HandleIntuitionRetainAsync", Methods)!;
            CardModel? retained = await (Task<CardModel?>)retainMethod.Invoke(lens, [ctx, f.Player, handCard, false])!;
            Check(ReferenceEquals(retained, handCard) && handCard.ShouldRetainThisTurn,
                "Intuition must give selected hand card single-turn Retain.");
        }

        // 4. Subtlety (察微): First discard or exhaust per turn -> +2 Energy, +1 Draw, +1 Dazed in discard pile
        {
            var f = NewCombatFixture();
            var lens = (DescartesThinkingLens)ModelDb.Relic<DescartesThinkingLens>().ToMutable();
            Put(lens, "LensVariantPayload", "subtlety");
            Put(lens, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { lens });
            await lens.BeforeCombatStart();
            await lens.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel draw1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel draw2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel disc1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel ex1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(draw1, silent: true);
            f.PlayerState.DrawPile.AddInternal(draw2, silent: true);

            int energyBefore = f.PlayerState.Energy;
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await lens.AfterCardDiscarded(ctx, disc1);
            Check(f.PlayerState.Energy == energyBefore + 2
                && f.PlayerState.Hand.Cards.Count == handBefore + 1
                && f.PlayerState.DiscardPile.Cards.Any(c => c is MegaCrit.Sts2.Core.Models.Cards.Dazed),
                "Subtlety first discard must grant +2 Energy, +1 Draw, and add 1 Dazed to discard pile.");

            // Second event (exhaust) in same turn must NOT trigger again
            int energyAfterFirst = f.PlayerState.Energy;
            int dazedCount = f.PlayerState.DiscardPile.Cards.Count(c => c is MegaCrit.Sts2.Core.Models.Cards.Dazed);
            await lens.AfterCardExhausted(ctx, ex1, causedByEthereal: false);
            Check(f.PlayerState.Energy == energyAfterFirst
                && f.PlayerState.DiscardPile.Cards.Count(c => c is MegaCrit.Sts2.Core.Models.Cards.Dazed) == dazedCount,
                "Subtlety must trigger only once per turn across both discard and exhaust.");
        }
    }

    private static async Task CheckLockeAndBerkeleyAsync()
    {
        ModelDb.Inject(typeof(LockeCargoLedger));
        ModelDb.Inject(typeof(BerkeleySecondObserverSeal));
        ModelDb.Inject(typeof(LockeCargoIdentity));
        ModelDb.Inject(typeof(BerkeleyPerceivedMark));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.BufferPower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. LockeCargoLedger (WitnessMemory): combat start draw 2; shuffle pick up to 2 cards -> hand + 0 cost this turn
        {
            var f = NewCombatFixture();
            var ledger = (LockeCargoLedger)ModelDb.Relic<LockeCargoLedger>().ToMutable();
            Put(ledger, "LedgerVariantPayload", "witness_memory");
            Put(ledger, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { ledger });
            await ledger.BeforeCombatStart();

            CardModel c1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel c2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel c3 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel c4 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DrawPile.AddInternal(c1, silent: true);
            f.PlayerState.DrawPile.AddInternal(c2, silent: true);
            f.PlayerState.DrawPile.AddInternal(c3, silent: true);
            f.PlayerState.DrawPile.AddInternal(c4, silent: true);

            await ledger.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await ledger.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.PlayerState.Hand.Cards.Count == handBefore + 2, "WitnessMemory must draw 2 extra cards at combat start.");

            var shuffleMethod = typeof(LockeCargoLedger).GetMethod("HandleWitnessShuffleAsync", Methods)!;
            var picked = await (Task<IReadOnlyList<CardModel>>)shuffleMethod.Invoke(ledger, [ctx, f.Player, new[] { c3, c4 }, false])!;
            Check(picked.Count == 2 && ledger.TryModifyEnergyCostInCombat(c3, 2m, out decimal cost3) && cost3 == 0m
                && ledger.TryModifyEnergyCostInCombat(c4, 2m, out decimal cost4) && cost4 == 0m,
                "WitnessMemory shuffle must add up to 2 cards to hand with 0 cost this turn.");
            await ledger.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            Check(!ledger.TryModifyEnergyCostInCombat(c3, 2m, out _), "WitnessMemory 0-cost must clear at end of turn.");
        }

        // 2. BerkeleySecondObserverSeal: combat start 2 Buffer; end of turn Retain up to 2 cards with -1 cost next turn
        {
            var f = NewCombatFixture();
            var seal = (BerkeleySecondObserverSeal)ModelDb.Relic<BerkeleySecondObserverSeal>().ToMutable();
            Put(seal, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { seal });
            await seal.BeforeCombatStart();
            await seal.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await seal.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.BufferPower>() == 2,
                "SecondObserverSeal must grant 2 Buffer at combat start.");

            CardModel bash1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel bash2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.Hand.AddInternal(bash1, silent: true);
            f.PlayerState.Hand.AddInternal(bash2, silent: true);
            var retainMethod = typeof(BerkeleySecondObserverSeal).GetMethod("HandleRetainAndDiscountAsync", Methods)!;
            var retained = await (Task<IReadOnlyList<CardModel>>)retainMethod.Invoke(seal, [ctx, f.Player, new[] { bash1, bash2 }, false])!;
            Check(retained.Count == 2 && bash1.ShouldRetainThisTurn && bash2.ShouldRetainThisTurn,
                "SecondObserverSeal must retain up to 2 cards at end of turn.");
            Check(!seal.TryModifyEnergyCostInCombat(bash1, 2m, out _), "Discount must not apply until next turn.");
            await seal.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            Check(seal.TryModifyEnergyCostInCombat(bash1, 2m, out decimal next1) && next1 == 1m
                && seal.TryModifyEnergyCostInCombat(bash2, 2m, out decimal next2) && next2 == 1m,
                "Retained cards must cost 1 less next turn.");
        }
    }

    private static async Task CheckHumeKantKnowledgeAndHusserlAct3Async()
    {
        ModelDb.Inject(typeof(HumeRouteLedger));
        ModelDb.Inject(typeof(HusserlEpocheClip));
        ModelDb.Inject(typeof(HumeInduction));
        ModelDb.Inject(typeof(KantKnowledgeSynthesis));
        ModelDb.Inject(typeof(HusserlEpoche));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. HumeRouteLedger (LimitedInference): predict Attack on drawn Attack -> +1 Energy + upgraded 0-cost copy in hand
        {
            var f = NewCombatFixture();
            var hume = (HumeRouteLedger)ModelDb.Relic<HumeRouteLedger>().ToMutable();
            Put(hume, "LedgerVariantPayload", "limited_inference");
            Put(hume, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { hume });
            await hume.BeforeCombatStart();
            await hume.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            int energyBefore = f.PlayerState.Energy;
            int handBefore = f.PlayerState.Hand.Cards.Count;
            var predMethod = typeof(HumeRouteLedger).GetMethod("HandleLimitedInferenceDrawAsync", Methods)!;
            bool hit = await (Task<bool>)predMethod.Invoke(hume, [ctx, bash, CardType.Attack, false])!;
            Check(hit && f.PlayerState.Energy == energyBefore + 1 && f.PlayerState.Hand.Cards.Count == handBefore + 1,
                "Hume LimitedInference correct prediction must grant +1 Energy and add an upgraded copy to hand.");
            CardModel addedCopy = f.PlayerState.Hand.Cards.Last();
            Check(addedCopy.IsUpgraded && hume.TryModifyEnergyCostInCombat(addedCopy, 2m, out decimal copyCost) && copyCost == 0m,
                "Hume LimitedInference added copy must be upgraded and 0-cost this turn.");
        }

        // 2. HumeRouteLedger (EmpiricalBoundaryWithBlock): inspect top 3 -> put 1 bottom -> play inspected drawn card -> +1 Energy + 8 Block
        {
            var f = NewCombatFixture();
            var hume = (HumeRouteLedger)ModelDb.Relic<HumeRouteLedger>().ToMutable();
            Put(hume, "LedgerVariantPayload", "empirical_boundary_block");
            Put(hume, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { hume });
            await hume.BeforeCombatStart();
            await hume.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel c1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel c2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel c3 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DrawPile.AddInternal(c1, silent: true);
            f.PlayerState.DrawPile.AddInternal(c2, silent: true);
            f.PlayerState.DrawPile.AddInternal(c3, silent: true);

            var inspectMethod = typeof(HumeRouteLedger).GetMethod("HandleBoundaryInspectAsync", Methods)!;
            await (Task<IReadOnlyList<CardModel>>)inspectMethod.Invoke(hume, [ctx, f.Player, new[] { c3 }, false])!;
            Check(ReferenceEquals(f.PlayerState.DrawPile.Cards.Last(), c3), "Selected card must move to bottom.");
            f.PlayerState.Hand.AddInternal(c1, silent: true);
            await hume.AfterPlayerTurnStart(ctx, f.Player);

            int energyBefore = f.PlayerState.Energy;
            int blockBefore = f.Player.Creature.Block;
            await hume.AfterCardPlayed(ctx, new CardPlay
            {
                Card = c1, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.PlayerState.Energy == energyBefore + 1 && f.Player.Creature.Block == blockBefore + 8,
                "EmpiricalBoundaryWithBlock first inspected play must grant +1 Energy and +8 Block.");
        }

        // 3. HusserlEpocheClip: Turn 1 clip 1 hand card + draw 1; Turn 2 return upgraded + 0-cost this turn
        {
            var f = NewCombatFixture();
            var clip = (HusserlEpocheClip)ModelDb.Relic<HusserlEpocheClip>().ToMutable();
            Put(clip, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { clip });
            await clip.BeforeCombatStart();
            await clip.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel target = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel draw1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(target, silent: true);
            f.PlayerState.DrawPile.AddInternal(draw1, silent: true);

            var clipMethod = typeof(HusserlEpocheClip).GetMethod("HandleTurnStartClipFlowAsync", Methods)!;
            CardModel? clipped = await (Task<CardModel?>)clipMethod.Invoke(clip, [ctx, f.Player, target, false])!;
            Check(ReferenceEquals(clipped, target)
                && !f.PlayerState.Hand.Cards.Any(c => ReferenceEquals(c, target))
                && f.PlayerState.Hand.Cards.Any(c => ReferenceEquals(c, draw1)),
                "EpocheClip must remove clipped card from hand and draw 1 replacement card.");

            // Turn 2: return target upgraded and 0-cost this turn
            await clip.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await (Task<CardModel?>)clipMethod.Invoke(clip, [ctx, f.Player, null, true])!;
            Check(f.PlayerState.Hand.Cards.Any(c => ReferenceEquals(c, target))
                && target.IsUpgraded
                && clip.TryModifyEnergyCostInCombat(target, 2m, out decimal freeCost) && freeCost == 0m,
                "EpocheClip must return clipped card next turn upgraded and 0-cost.");
        }
    }

    private static async Task CheckLegislationBranchRelicsAsync()
    {
        ModelDb.Inject(typeof(FichteSelfPositedRuler));
        ModelDb.Inject(typeof(HegelMutualHammerMark));
        ModelDb.Inject(typeof(MarxLaborLedger));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.RegenPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.VulnerablePower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. FichteSelfPositedRuler: combat start 4 Plating; <=3 manual plays -> +3 Plating + retrieve 1 from discard (0 cost next turn)
        {
            var f = NewCombatFixture();
            var ruler = (FichteSelfPositedRuler)ModelDb.Relic<FichteSelfPositedRuler>().ToMutable();
            Put(ruler, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { ruler });
            await ruler.BeforeCombatStart();
            await ruler.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await ruler.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 4,
                "Fichte ruler must grant 4 Plating at combat start.");

            CardModel fromDiscard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DiscardPile.AddInternal(fromDiscard, silent: true);
            var endMethod = typeof(FichteSelfPositedRuler).GetMethod("HandleEndTurnBonusAsync", Methods)!;
            CardModel? retrieved = await (Task<CardModel?>)endMethod.Invoke(ruler, [ctx, f.Player, fromDiscard, false])!;
            Check(ReferenceEquals(retrieved, fromDiscard)
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 7
                && fromDiscard.ShouldRetainThisTurn,
                "Fichte end-turn bonus (<=3 plays) must grant +3 Plating and retrieve 1 discard card with Retain.");

            await ruler.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            Check(ruler.TryModifyEnergyCostInCombat(fromDiscard, 2m, out decimal nextCost) && nextCost == 0m,
                "Fichte retrieved card must cost 0 next turn.");
        }

        // 2. HegelMutualHammerMark: 2 consecutive differently-named Attacks -> 2 Vulnerable (once per turn)
        {
            var f = NewCombatFixture();
            var mark = (HegelMutualHammerMark)ModelDb.Relic<HegelMutualHammerMark>().ToMutable();
            Put(mark, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { mark });
            await mark.BeforeCombatStart();
            await mark.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DiscardPile.AddInternal(strike, silent: true);
            f.PlayerState.DiscardPile.AddInternal(bash, silent: true);
            CardPlay MkPlay(CardModel c) => new()
            {
                Card = c, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            };

            await mark.AfterCardPlayed(ctx, MkPlay(strike));
            Check(f.Enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VulnerablePower>() == 0,
                "Single attack must not trigger Hegel Hammer Mark.");
            await mark.AfterCardPlayed(ctx, MkPlay(strike));
            Check(f.Enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VulnerablePower>() == 0,
                "Same-named consecutive attacks must not trigger Hegel Hammer Mark.");
            Check(mark.ModifyCardPlayCount(bash, f.Enemy, 1) == 2,
                "Hegel Hammer Mark must increase playCount to 2 on 2nd consecutive differently-named Attack.");
            await mark.AfterCardPlayed(ctx, MkPlay(bash));
            Check(f.Enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VulnerablePower>() >= 2,
                "Two consecutive differently-named Attacks must apply 2 Vulnerable.");
        }

        // 3. MarxLaborLedger: cumulative 4 Energy spent -> upgrade 1 hand card, +2 Regen, 14 AOE damage
        {
            var f = NewCombatFixture();
            var marx = (MarxLaborLedger)ModelDb.Relic<MarxLaborLedger>().ToMutable();
            Put(marx, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { marx });
            await marx.BeforeCombatStart();

            CardModel handCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(handCard, silent: true);
            int enemyHpBefore = f.Enemy.CurrentHp;

            CardPlay SpendPlay(int spent) => new()
            {
                Card = handCard, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = spent, EnergyValue = spent, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            };

            await marx.AfterCardPlayed(ctx, SpendPlay(2));
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.RegenPower>() == 0,
                "Spending 2 Energy must not trigger Marx Labor Ledger yet.");
            await marx.AfterCardPlayed(ctx, SpendPlay(2));
            Check(handCard.IsUpgraded
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.RegenPower>() == 2
                && f.Enemy.CurrentHp == enemyHpBefore - 14,
                "Cumulative 4 Energy spent must upgrade 1 hand card, grant 2 Regen, and deal 14 damage to enemies.");
        }
    }

    private static async Task CheckIntuitionBranchRelicsAsync()
    {
        ModelDb.Inject(typeof(HeideggerNotchedHammer));
        ModelDb.Inject(typeof(MerleauPontyBlindCane));
        ModelDb.Inject(typeof(GadamerLayeredBlueprint));
        ModelDb.Inject(typeof(RicoeurDoubleTestimony));
        ModelDb.Inject(typeof(BeauvoirTwoSignatures));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.VigorPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.StretchPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Dazed));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. HeideggerNotchedHammer: first Skill sets highest-cost hand card to 0; drawing Unplayable exhausts + 12 Block + 12 AOE
        {
            var f = NewCombatFixture();
            var hammer = (HeideggerNotchedHammer)ModelDb.Relic<HeideggerNotchedHammer>().ToMutable();
            Put(hammer, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { hammer });
            await hammer.BeforeCombatStart();
            await hammer.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(strike, silent: true);
            f.PlayerState.Hand.AddInternal(bash, silent: true);

            await hammer.AfterCardPlayed(ctx, new CardPlay
            {
                Card = defend, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(hammer.TryModifyEnergyCostInCombat(bash, 2m, out decimal bashCost) && bashCost == 0m,
                "Heidegger Notched Hammer must set highest-cost hand card (Bash) to 0 cost after first Skill.");

            CardModel dazed = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Dazed))), f.Player);
            f.PlayerState.Hand.AddInternal(dazed, silent: true);
            int enemyHpBefore = f.Enemy.CurrentHp;
            await hammer.AfterCardDrawn(ctx, dazed, fromHandDraw: true);
            Check(f.PlayerState.ExhaustPile.Cards.Contains(dazed)
                && f.Player.Creature.Block == 12
                && f.Enemy.CurrentHp == enemyHpBefore - 12,
                "Heidegger Notched Hammer must exhaust drawn Unplayable card, gain 12 Block, and deal 12 damage.");
        }

        // 2. MerleauPontyBlindCane: discard triggers grant 4 Vigor + 4 Stretch (max 2 per turn)
        {
            var f = NewCombatFixture();
            var cane = (MerleauPontyBlindCane)ModelDb.Relic<MerleauPontyBlindCane>().ToMutable();
            Put(cane, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { cane });
            await cane.BeforeCombatStart();
            await cane.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel c1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            await cane.AfterCardDiscarded(ctx, c1);
            await cane.AfterCardDiscarded(ctx, c1);
            await cane.AfterCardDiscarded(ctx, c1);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 8
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 8,
                "Merleau-Ponty Blind Cane must grant 4 Vigor + 4 Stretch up to 2 discards per turn.");
        }

        // 3. GadamerLayeredBlueprint: 2nd distinct CardType copies earliest discard card upgraded, 0-cost, Exhaust
        {
            var f = NewCombatFixture();
            var bp = (GadamerLayeredBlueprint)ModelDb.Relic<GadamerLayeredBlueprint>().ToMutable();
            Put(bp, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { bp });
            await bp.BeforeCombatStart();
            await bp.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel earliest = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel later = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DiscardPile.AddInternal(earliest, silent: true);
            f.PlayerState.DiscardPile.AddInternal(later, silent: true);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await bp.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Count == handBefore, "First card type must not trigger Gadamer Blueprint yet.");
            await bp.AfterCardPlayed(ctx, new CardPlay
            {
                Card = defend, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            CardModel? copy = f.PlayerState.Hand.Cards.LastOrDefault();
            Check(copy is not null
                && copy.IsUpgraded
                && copy.Keywords.Contains(CardKeyword.Exhaust)
                && bp.TryModifyEnergyCostInCombat(copy, 2m, out decimal copyCost) && copyCost == 0m,
                "Gadamer Layered Blueprint must add an Upgraded, 0-cost, Exhaust copy of earliest discard card.");
        }

        // 4. RicoeurDoubleTestimony: Attack pulls Skill (-1 cost), Skill pulls Attack (-1 cost)
        {
            var f = NewCombatFixture();
            var testimony = (RicoeurDoubleTestimony)ModelDb.Relic<RicoeurDoubleTestimony>().ToMutable();
            Put(testimony, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { testimony });
            await testimony.BeforeCombatStart();
            await testimony.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel drawSkill = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel drawAttack = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DrawPile.AddInternal(drawSkill, silent: true);
            f.PlayerState.DrawPile.AddInternal(drawAttack, silent: true);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            await testimony.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Contains(drawSkill)
                && testimony.TryModifyEnergyCostInCombat(drawSkill, 1m, out decimal skillCost) && skillCost == 0m,
                "Ricoeur Double Testimony must pull 1 Skill with -1 cost on first Attack.");

            await testimony.AfterCardPlayed(ctx, new CardPlay
            {
                Card = drawSkill, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Contains(drawAttack)
                && testimony.TryModifyEnergyCostInCombat(drawAttack, 2m, out decimal atkCost) && atkCost == 1m,
                "Ricoeur Double Testimony must pull 1 Attack with -1 cost on first Skill.");
        }

        // 5. BeauvoirTwoSignatures: 0-cost -> 8 Vigor + draw 1; >=2-cost -> 10 Block + retain Block next turn
        {
            var f = NewCombatFixture();
            var sig = (BeauvoirTwoSignatures)ModelDb.Relic<BeauvoirTwoSignatures>().ToMutable();
            Put(sig, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { sig });
            await sig.BeforeCombatStart();
            await sig.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel zeroCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel highCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel drawCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(drawCard, silent: true);
            await sig.AfterCardPlayed(ctx, new CardPlay
            {
                Card = zeroCard, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 8
                && f.PlayerState.Hand.Cards.Contains(drawCard),
                "Beauvoir Two Signatures must grant 8 Vigor and draw 1 on first 0-cost card.");

            await sig.AfterCardPlayed(ctx, new CardPlay
            {
                Card = highCard, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 2, EnergyValue = 2, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            Check(f.Player.Creature.Block == 10 && !sig.ShouldClearBlock(f.Player.Creature),
                "Beauvoir Two Signatures must grant 10 Block and retain Block at next turn start on >=2-cost card.");
            await sig.AfterPlayerTurnStart(ctx, f.Player);
            Check(sig.ShouldClearBlock(f.Player.Creature),
                "Beauvoir Two Signatures retain-block flag must clear after next turn starts.");
        }
    }

    private static async Task CheckSubtletyBranchRelicsAsync()
    {
        ModelDb.Inject(typeof(FreudDreamFolder));
        ModelDb.Inject(typeof(LacanRevisedSlip));
        ModelDb.Inject(typeof(ButlerReprintedRegistry));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.NeurosurgePower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. FreudDreamFolder: end of turn presses 1 discard card; next turn take to hand at 0 cost OR exhaust + draw 2
        {
            var f = NewCombatFixture();
            var folder = (FreudDreamFolder)ModelDb.Relic<FreudDreamFolder>().ToMutable();
            Put(folder, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { folder });
            await folder.BeforeCombatStart();

            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DiscardPile.AddInternal(bash, silent: true);
            await folder.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            Check(!f.PlayerState.DiscardPile.Cards.Contains(bash), "Freud Dream Folder must remove pressed card from discard.");

            await folder.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            var resolveMethod = typeof(FreudDreamFolder).GetMethod("ResolvePressedCardAsync", Methods)!;
            await (Task<bool>)resolveMethod.Invoke(folder, [ctx, f.Player, (bool?)true])!;
            Check(f.PlayerState.Hand.Cards.Contains(bash)
                && folder.TryModifyEnergyCostInCombat(bash, 2m, out decimal zeroCost) && zeroCost == 0m,
                "Freud Dream Folder taking revealed card must add to hand at 0 cost this turn.");

            // Second turn: exhaust + draw 2
            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel d1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel d2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DiscardPile.AddInternal(strike, silent: true);
            f.PlayerState.DrawPile.AddInternal(d1, silent: true);
            f.PlayerState.DrawPile.AddInternal(d2, silent: true);
            await folder.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            await folder.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await (Task<bool>)resolveMethod.Invoke(folder, [ctx, f.Player, (bool?)false])!;
            Check(f.PlayerState.ExhaustPile.Cards.Contains(strike)
                && f.PlayerState.Hand.Cards.Count == handBefore + 2,
                "Freud Dream Folder skipping revealed card must Exhaust it and draw 2 cards.");
        }

        // 2. LacanRevisedSlip: first single-target Attack applies 4 Neurosurge + 0-cost random hand card + 4 Neurosurge to 2nd enemy
        {
            var f = NewCombatFixture();
            var enemy2 = f.AddEnemy(8);
            var slip = (LacanRevisedSlip)ModelDb.Relic<LacanRevisedSlip>().ToMutable();
            Put(slip, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { slip });
            await slip.BeforeCombatStart();
            await slip.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.Hand.AddInternal(bash, silent: true);

            await slip.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.NeurosurgePower>() == 4
                && enemy2.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.NeurosurgePower>() == 4
                && slip.TryModifyEnergyCostInCombat(bash, 2m, out decimal freeCost) && freeCost == 0m,
                "Lacan Revised Slip must apply 4 Neurosurge to target and 2nd enemy and set random other hand card to 0 cost.");
        }

        // 3. ButlerReprintedRegistry: select 1 hand card -> -1 cost + Attack=+10 Block / Skill=12 AOE / Power=+1 Energy & draw 2
        {
            var f = NewCombatFixture();
            var reg = (ButlerReprintedRegistry)ModelDb.Relic<ButlerReprintedRegistry>().ToMutable();
            Put(reg, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { reg });
            await reg.BeforeCombatStart();
            await reg.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel atk = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.Hand.AddInternal(atk, silent: true);
            var selectMethod = typeof(ButlerReprintedRegistry).GetMethod("SelectCardToRewriteAsync", Methods)!;
            await (Task<CardModel?>)selectMethod.Invoke(reg, [ctx, f.Player, atk])!;
            Check(reg.TryModifyEnergyCostInCombat(atk, 2m, out decimal discounted) && discounted == 1m,
                "Butler Reprinted Registry must discount selected card by 1 this turn.");

            await reg.AfterCardPlayed(ctx, new CardPlay
            {
                Card = atk, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Player.Creature.Block == 10,
                "Butler Reprinted Registry must grant 10 Block when rewritten Attack is played.");

            // Next turn: Skill -> 12 damage to ALL enemies
            await reg.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            CardModel skill = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(skill, silent: true);
            await (Task<CardModel?>)selectMethod.Invoke(reg, [ctx, f.Player, skill])!;
            int enemyHpBefore = f.Enemy.CurrentHp;
            await reg.AfterCardPlayed(ctx, new CardPlay
            {
                Card = skill, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Enemy.CurrentHp == enemyHpBefore - 12,
                "Butler Reprinted Registry must deal 12 damage to enemies when rewritten Skill is played.");
        }
    }

    private static async Task CheckAristotleTabletVariantsAsync()
    {
        ModelDb.Inject(typeof(AristotleCategoryTablet));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Cards.Inflame));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.PlatingPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.VigorPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.StretchPower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. Reference (实指): 1-cost tier discounts next 2 1-cost cards; 0-cost tier draws 1 + 4 Stretch
        {
            var f = NewCombatFixture();
            var tablet = (AristotleCategoryTablet)ModelDb.Relic<AristotleCategoryTablet>().ToMutable();
            Put(tablet, "TabletVariantPayload", "reference");
            Put(tablet, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { tablet });
            await tablet.BeforeCombatStart();
            await tablet.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(tablet.TryModifyEnergyCostInCombat(defend, 1m, out decimal discCost) && discCost == 0m,
                "Aristotle Reference (1-cost tier) must discount next 1-cost card by 1.");

            // Next turn: 0-cost tier draws 1 + 4 Stretch on follow-up 0-cost card
            await tablet.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            CardModel drawCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(drawCard, silent: true);
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = defend, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 0, EnergyValue = 0, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Contains(drawCard)
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 4,
                "Aristotle Reference (0-cost tier) must draw 1 and grant 4 Stretch.");
        }

        // 2. Diagram (排图): combat start moves 1 Attack + 1 Skill to top of draw pile; Attack->Skill grants 4 Plating
        {
            var f = NewCombatFixture();
            var tablet = (AristotleCategoryTablet)ModelDb.Relic<AristotleCategoryTablet>().ToMutable();
            Put(tablet, "TabletVariantPayload", "diagram");
            Put(tablet, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { tablet });
            await tablet.BeforeCombatStart();
            await tablet.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel power = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Inflame))), f.Player);
            CardModel atk = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel skl = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(power, silent: true);
            f.PlayerState.DrawPile.AddInternal(atk, silent: true);
            f.PlayerState.DrawPile.AddInternal(skl, silent: true);

            await tablet.BeforeHandDraw(f.Player, ctx, f.Combat);
            Check(f.PlayerState.DrawPile.Cards[0].Type == CardType.Attack
                && f.PlayerState.DrawPile.Cards[1].Type == CardType.Skill,
                "Aristotle Diagram must move 1 Attack and 1 Skill to the top of DrawPile at combat start.");

            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = atk, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = skl, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 4,
                "Aristotle Diagram must grant 4 Plating on first Attack immediately followed by Skill.");
        }

        // 3. Contrast (参照): equal Attacks & Skills (>=1) -> next turn 5 Vigor + 5 Stretch
        {
            var f = NewCombatFixture();
            var tablet = (AristotleCategoryTablet)ModelDb.Relic<AristotleCategoryTablet>().ToMutable();
            Put(tablet, "TabletVariantPayload", "contrast");
            Put(tablet, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { tablet });
            await tablet.BeforeCombatStart();
            await tablet.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel atk = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel skl = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = atk, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            await tablet.AfterCardPlayed(ctx, new CardPlay
            {
                Card = skl, Player = f.Player, Target = null, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            await tablet.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            await tablet.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await tablet.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 5
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 5,
                "Aristotle Contrast must grant 5 Vigor and 5 Stretch next turn when Attacks == Skills >= 1.");
        }
    }

    private static async Task CheckAristotleBLineAsync()
    {
        ModelDb.Inject(typeof(FregeTwinStarTag));
        ModelDb.Inject(typeof(GorgiasSealedWaxStamp));
        ModelDb.Inject(typeof(OckhamNameScraper));
        ModelDb.Inject(typeof(RussellDefiniteBadge));
        ModelDb.Inject(typeof(FregeSense));
        ModelDb.Inject(typeof(GorgiasSpeechInquiry));
        ModelDb.Inject(typeof(OckhamNamesInquiry));
        ModelDb.Inject(typeof(RussellAnalysis));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. FregeTwinStarTag: 2nd differently-named Attack vs same enemy -> 1.5x damage + 0-cost Exhaust Skill in hand
        {
            var f = NewCombatFixture();
            var tag = (FregeTwinStarTag)ModelDb.Relic<FregeTwinStarTag>().ToMutable();
            Put(tag, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { tag });
            await tag.BeforeCombatStart();
            await tag.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);

            await tag.AfterCardPlayed(ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            decimal mult = tag.ModifyDamageMultiplicative(f.Enemy, 8m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, f.Player.Creature, bash, null);
            Check(mult == 1.5m, $"FregeTwinStarTag must multiply 2nd differently-named Attack damage by 1.5x (got {mult}).");
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await tag.AfterCardPlayed(ctx, new CardPlay
            {
                Card = bash, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 2, EnergyValue = 2, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            });
            Check(f.PlayerState.Hand.Cards.Count == handBefore + 1, "FregeTwinStarTag must add 1 random Skill to hand.");
            CardModel added = f.PlayerState.Hand.Cards[^1];
            Check(added.Type == CardType.Skill && added.Keywords.Contains(CardKeyword.Exhaust)
                && tag.TryModifyEnergyCostInCombat(added, 2m, out decimal tempCost) && tempCost == 0m,
                "FregeTwinStarTag added Skill must be 0-cost temporary Exhaust copy.");
        }

        // 2. GorgiasSealedWaxStamp: wrong declaration discards top card and grants 6 Vigor + 6 Stretch
        {
            var f = NewCombatFixture();
            var stamp = (GorgiasSealedWaxStamp)ModelDb.Relic<GorgiasSealedWaxStamp>().ToMutable();
            Put(stamp, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stamp });
            await stamp.BeforeCombatStart();
            await stamp.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel top = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(top, silent: true);

            var method = typeof(GorgiasSealedWaxStamp).GetMethod("HandleTurnDeclarationAsync", Methods)!;
            bool? hit = await (Task<bool?>)method.Invoke(stamp, [ctx, f.Player, CardType.Skill, false])!;
            Check(hit == false && f.PlayerState.DiscardPile.Cards.Contains(top)
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 6
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 6,
                "GorgiasSealedWaxStamp wrong declaration must discard top card and grant 6 Vigor + 6 Stretch.");
        }

        // 3. OckhamNameScraper: combat start trims up to 3 cards; <= 15 total cards -> 5 Plating + 6 Vigor
        {
            var f = NewCombatFixture();
            var scraper = (OckhamNameScraper)ModelDb.Relic<OckhamNameScraper>().ToMutable();
            Put(scraper, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { scraper });
            await scraper.BeforeCombatStart();
            await scraper.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            List<CardModel> cards = [];
            for (int i = 0; i < 16; i++)
            {
                CardModel c = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
                f.PlayerState.DrawPile.AddInternal(c, silent: true);
                cards.Add(c);
            }
            var trimMethod = typeof(OckhamNameScraper).GetMethod("HandleCombatStartTrimAsync", Methods)!;
            int removed = await (Task<int>)trimMethod.Invoke(scraper, [ctx, f.Player, cards.Take(2).ToList(), false])!;
            Check(removed == 2 && f.PlayerState.DrawPile.Cards.Count == 14,
                "OckhamNameScraper must temporarily remove selected cards from draw pile.");

            await scraper.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 5
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 6,
                "OckhamNameScraper must grant 5 Plating and 6 Vigor when total pile cards <= 15.");
        }

        // 4. RussellDefiniteBadge: DefiniteDescription & LogicalAtomism
        {
            // DefiniteDescription: 1st card played -> unique type card in hand upgraded + 0-cost + 8 Stretch
            var f = NewCombatFixture();
            var badge = (RussellDefiniteBadge)ModelDb.Relic<RussellDefiniteBadge>().ToMutable();
            Put(badge, "VariantPayload", "DEFINITE_DESCRIPTION");
            Put(badge, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { badge });
            await badge.BeforeCombatStart();
            await badge.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel played = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel uniquePower = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Inflame))), f.Player);
            CardModel s1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel s2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(uniquePower, silent: true);
            f.PlayerState.Hand.AddInternal(s1, silent: true);
            f.PlayerState.Hand.AddInternal(s2, silent: true);

            await badge.AfterCardPlayed(ctx, new CardPlay
            {
                Card = played, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(uniquePower.IsUpgraded
                && badge.TryModifyEnergyCostInCombat(uniquePower, 1m, out decimal zeroCost) && zeroCost == 0m
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 8,
                "RussellDefiniteBadge (DefiniteDescription) must upgrade the sole-type card, set its cost to 0, and grant 8 Stretch.");

            // LogicalAtomism: pull up to 2 singleton cards from draw pile & boost +6 damage and +6 Block
            var f2 = NewCombatFixture();
            var atomBadge = (RussellDefiniteBadge)ModelDb.Relic<RussellDefiniteBadge>().ToMutable();
            Put(atomBadge, "VariantPayload", "LOGICAL_ATOMISM");
            Put(atomBadge, "Owner", f2.Player);
            Set(f2.Player, "_relics", new List<RelicModel> { atomBadge });
            await atomBadge.BeforeCombatStart();
            await atomBadge.BeforeSideTurnStart(ctx, CombatSide.Player, [f2.Player.Creature], f2.Combat);

            CardModel dup1 = f2.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f2.Player);
            CardModel dup2 = f2.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f2.Player);
            CardModel single1 = f2.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f2.Player);
            CardModel single2 = f2.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f2.Player);
            f2.PlayerState.DrawPile.AddInternal(dup1, silent: true);
            f2.PlayerState.DrawPile.AddInternal(dup2, silent: true);
            f2.PlayerState.DrawPile.AddInternal(single1, silent: true);
            f2.PlayerState.DrawPile.AddInternal(single2, silent: true);

            await atomBadge.AfterPlayerTurnStart(ctx, f2.Player);
            Check(f2.PlayerState.Hand.Cards.Contains(single1) && f2.PlayerState.Hand.Cards.Contains(single2)
                && !f2.PlayerState.Hand.Cards.Contains(dup1),
                "RussellDefiniteBadge (LogicalAtomism) must pull singleton cards and skip duplicates.");
            Check(atomBadge.ModifyDamageAdditive(f2.Enemy, 8m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, f2.Player.Creature, single1, null) == 6m
                && atomBadge.ModifyBlockAdditive(f2.Player.Creature, 5m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, single2, null) == 6m,
                "RussellDefiniteBadge (LogicalAtomism) must grant +6 damage and +6 Block to pulled singletons.");
        }
    }

    private static async Task CheckAristotleCLineAsync()
    {
        ModelDb.Inject(typeof(WittgensteinGameRuleCard));
        ModelDb.Inject(typeof(CarnapTranslationTable));
        ModelDb.Inject(typeof(AustinWitnessSeal));
        ModelDb.Inject(typeof(WittgensteinGame));
        ModelDb.Inject(typeof(CarnapFrameworkChoice));
        ModelDb.Inject(typeof(AustinSpeechAct));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.ThornsPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.BufferPower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. WittgensteinGameRuleCard: real OnPlayWrapper sequence (PlayPile -> ModifyCardPlayResultLocation -> AfterCardPlayed -> ResultPile)
        {
            var f = NewCombatFixture();
            var rule = (WittgensteinGameRuleCard)ModelDb.Relic<WittgensteinGameRuleCard>().ToMutable();
            Put(rule, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { rule });
            await rule.BeforeCombatStart();
            await rule.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            var chooseMethod = typeof(WittgensteinGameRuleCard).GetMethod("HandleCombatStartRuleChoiceAsync", Methods)!;
            var ruleEnumType = T("WittgensteinRuleKind");
            object sameCost = Enum.Parse(ruleEnumType, "SameCost");
            await (Task)chooseMethod.Invoke(rule, [ctx, f.Player, sameCost, false])!;

            async Task PlayInRealOrder(CardModel c, PileType defaultResultPile = PileType.Discard)
            {
                if (c.Pile?.Type == PileType.Hand) f.PlayerState.Hand.RemoveInternal(c, silent: true);
                f.PlayerState.PlayPile.AddInternal(c, silent: true);
                var resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 };
                CardLocation resultLoc = rule.ModifyCardPlayResultLocation(
                    c, isAutoPlay: false, resources, new CardLocation { pileType = defaultResultPile });
                await rule.AfterCardPlayed(ctx, new CardPlay
                {
                    Card = c, Player = f.Player, Target = null, ResultPile = resultLoc.pileType,
                    Resources = resources, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
                });
                f.PlayerState.PlayPile.RemoveInternal(c, silent: true);
                if (resultLoc.pileType == PileType.Hand) f.PlayerState.Hand.AddInternal(c, silent: true);
                else if (resultLoc.pileType == PileType.Exhaust) f.PlayerState.ExhaustPile.AddInternal(c, silent: true);
                else f.PlayerState.DiscardPile.AddInternal(c, silent: true);
            }

            CardModel c1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel c2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel c3 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(c1, silent: true);
            f.PlayerState.Hand.AddInternal(c2, silent: true);
            f.PlayerState.Hand.AddInternal(c3, silent: true);

            await PlayInRealOrder(c1);
            await PlayInRealOrder(c2);
            Check(f.PlayerState.Hand.Cards.Contains(c2) && c2.Pile?.Type == PileType.Hand
                && rule.TryModifyEnergyCostInCombat(c2, 1m, out decimal zeroCost) && zeroCost == 0m
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ThornsPower>() == 4,
                "WittgensteinGameRuleCard must return 2nd matching card to Hand at 0 cost and grant 4 Thorns in real OnPlayWrapper order.");

            // Once per turn: 3rd matching card must NOT return to hand
            await PlayInRealOrder(c3);
            Check(c3.Pile?.Type == PileType.Discard
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ThornsPower>() == 4,
                "WittgensteinGameRuleCard must trigger at most once per turn.");

            // Cross-turn reset + Exhaust-bound card must NOT return to hand or become 0-cost
            await rule.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            Check(!rule.TryModifyEnergyCostInCombat(c2, 1m, out _), "Next turn must clear Game Rule Card 0-cost.");
            CardModel next1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel nextExhaust = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(next1, silent: true);
            f.PlayerState.Hand.AddInternal(nextExhaust, silent: true);
            await PlayInRealOrder(next1);
            await PlayInRealOrder(nextExhaust, PileType.Exhaust);
            Check(nextExhaust.Pile?.Type == PileType.Exhaust
                && !f.PlayerState.Hand.Cards.Contains(nextExhaust)
                && !rule.TryModifyEnergyCostInCombat(nextExhaust, 1m, out _),
                "Exhaust-bound card must not return to Hand or become 0-cost under Game Rule Card.");
        }

        // ENC-221: Verify game's SmartFormat parses ARISTOTLE_ROTATION_LEDGER.description cleanly for Rotation=true and Rotation=false
        {
            Type? smartType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("SmartFormat.Smart", throwOnError: false))
                .FirstOrDefault(t => t is not null);
            MethodInfo? formatMethod = smartType?.GetMethod("Format", [typeof(string), typeof(object[])]);
            Check(formatMethod is not null, "SmartFormat.Smart.Format(string, object[]) must be available in Godot runtime.");
            foreach (string lang in new[] { "zhs", "eng" })
            {
                string jsonPath = Path.Combine(Environment.CurrentDirectory, "content", "STS2Philosophers", "localization", lang, "relics.json");
                if (!File.Exists(jsonPath)) continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
                string template = doc.RootElement.GetProperty("ARISTOTLE_ROTATION_LEDGER.description").GetString()!;
                string fmtTrue = (string)formatMethod!.Invoke(null, [template, new object[] { new { Rotation = true } }])!;
                string fmtFalse = (string)formatMethod!.Invoke(null, [template, new object[] { new { Rotation = false } }])!;
                Check(!string.IsNullOrWhiteSpace(fmtTrue) && !string.IsNullOrWhiteSpace(fmtFalse) && fmtTrue != fmtFalse
                    && !fmtTrue.Contains("choose(", StringComparison.Ordinal) && !fmtFalse.Contains("choose(", StringComparison.Ordinal),
                    $"ARISTOTLE_ROTATION_LEDGER.description ({lang}) must format distinct non-empty text for Rotation=true and Rotation=false.");
            }
        }

        // 2. CarnapTranslationTable: swap cost of 1 Attack (Bash=2) and 1 Skill (Defend=1) + +5 damage & +5 Block
        {
            var f = NewCombatFixture();
            var table = (CarnapTranslationTable)ModelDb.Relic<CarnapTranslationTable>().ToMutable();
            Put(table, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { table });
            await table.BeforeCombatStart();
            await table.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(bash, silent: true);
            f.PlayerState.Hand.AddInternal(defend, silent: true);

            var swapMethod = typeof(CarnapTranslationTable).GetMethod("HandleTurnSwapAsync", Methods)!;
            bool swapped = await (Task<bool>)swapMethod.Invoke(table, [ctx, f.Player, bash, defend, false])!;
            Check(swapped
                && table.TryModifyEnergyCostInCombat(bash, 2m, out decimal newBash) && newBash == 1m
                && table.TryModifyEnergyCostInCombat(defend, 1m, out decimal newDefend) && newDefend == 2m
                && table.ModifyDamageAdditive(f.Enemy, 8m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, f.Player.Creature, bash, null) == 5m
                && table.ModifyBlockAdditive(f.Player.Creature, 5m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, defend, null) == 5m,
                "CarnapTranslationTable must swap Attack/Skill costs and grant +5 damage and +5 Block.");
        }

        // 3. AustinWitnessSeal: first 2 Powers replay (+1 playCount); keyword card grants 1 Buffer (max 3) + draw 2
        {
            var f = NewCombatFixture();
            var seal = (AustinWitnessSeal)ModelDb.Relic<AustinWitnessSeal>().ToMutable();
            Put(seal, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { seal });
            await seal.BeforeCombatStart();
            await seal.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel inflame = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Inflame))), f.Player);
            Check(seal.ModifyCardPlayCount(inflame, null, 1) == 2, "AustinWitnessSeal must replay 1st Power.");
            await seal.AfterCardPlayed(ctx, new CardPlay
            {
                Card = inflame, Player = f.Player, Target = null, ResultPile = PileType.None,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 2,
            });
            Check(seal.ModifyCardPlayCount(inflame, null, 1) == 2, "AustinWitnessSeal must replay 2nd Power.");
            await seal.AfterCardPlayed(ctx, new CardPlay
            {
                Card = inflame, Player = f.Player, Target = null, ResultPile = PileType.None,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 2,
            });
            Check(seal.ModifyCardPlayCount(inflame, null, 1) == 1, "AustinWitnessSeal must NOT replay 3rd Power.");

            CardModel exhaustCard = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            MegaCrit.Sts2.Core.Commands.CardCmd.ApplyKeyword(exhaustCard, CardKeyword.Exhaust);
            CardModel d1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            CardModel d2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(d1, silent: true);
            f.PlayerState.DrawPile.AddInternal(d2, silent: true);
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await seal.AfterCardPlayed(ctx, new CardPlay
            {
                Card = exhaustCard, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Exhaust,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.BufferPower>() == 1
                && f.PlayerState.Hand.Cards.Count == handBefore + 2,
                "AustinWitnessSeal must grant 1 Buffer and draw 2 cards on first Exhaust/Retain/Innate card each turn.");
        }
    }

    private static async Task CheckAristotleDLineAsync()
    {
        ModelDb.Inject(typeof(SaussureContrastType));
        ModelDb.Inject(typeof(LeviStraussWovenSpline));
        ModelDb.Inject(typeof(DerridaMarginPencil));
        ModelDb.Inject(typeof(SaussureSign));
        ModelDb.Inject(typeof(LeviStraussMyth));
        ModelDb.Inject(typeof(DerridaDeconstruction));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.RegenPower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. SaussureContrastType: 2 consecutive differently-named Attacks -> tutor 1 Skill from draw pile at 0 cost
        {
            var f = NewCombatFixture();
            var relic = (SaussureContrastType)ModelDb.Relic<SaussureContrastType>().ToMutable();
            Put(relic, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { relic });
            await relic.BeforeCombatStart();
            await relic.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel strike = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(defend, silent: true);

            var obsMethod = typeof(SaussureContrastType).GetMethod("ObserveCardPlayAsync", Methods)!;
            await (Task<CardModel?>)obsMethod.Invoke(relic, [ctx, new CardPlay
            {
                Card = strike, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            }, null])!;
            CardModel? tutored = await (Task<CardModel?>)obsMethod.Invoke(relic, [ctx, new CardPlay
            {
                Card = bash, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 2, EnergyValue = 2, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 1, PlayCount = 1,
            }, defend])!;
            Check(ReferenceEquals(tutored, defend) && f.PlayerState.Hand.Cards.Contains(defend)
                && relic.TryModifyEnergyCostInCombat(defend, 1m, out decimal zeroCost) && zeroCost == 0m,
                "SaussureContrastType must tutor a different-type card from draw pile at 0 cost.");
        }

        // 2. LeviStraussWovenSpline: swap highest & lowest non-X in hand; playing swapped card grants 4 Stretch + 2 Regen
        {
            var f = NewCombatFixture();
            var spline = (LeviStraussWovenSpline)ModelDb.Relic<LeviStraussWovenSpline>().ToMutable();
            Put(spline, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { spline });
            await spline.BeforeCombatStart();
            await spline.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player); // cost 2
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player); // cost 1
            f.PlayerState.Hand.AddInternal(bash, silent: true);
            f.PlayerState.Hand.AddInternal(defend, silent: true);

            await spline.AfterPlayerTurnStart(ctx, f.Player);
            Check(spline.TryModifyEnergyCostInCombat(bash, 2m, out decimal swappedBash) && swappedBash == 1m
                && spline.TryModifyEnergyCostInCombat(defend, 1m, out decimal swappedDefend) && swappedDefend == 2m,
                "LeviStraussWovenSpline must swap highest and lowest non-X card costs.");

            await spline.AfterCardPlayed(ctx, new CardPlay
            {
                Card = bash, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 4
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.RegenPower>() == 2,
                "LeviStraussWovenSpline must grant 4 Stretch and 2 Regen when playing a swapped card.");
        }

        // 3. DerridaMarginPencil: turn start draws bottom card, upgrades & -1 cost; turn end puts last played on bottom + 6 Thorns
        {
            var f = NewCombatFixture();
            var pencil = (DerridaMarginPencil)ModelDb.Relic<DerridaMarginPencil>().ToMutable();
            Put(pencil, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { pencil });
            await pencil.BeforeCombatStart();
            await pencil.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel top = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel bottom = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            f.PlayerState.DrawPile.AddInternal(top, silent: true);
            f.PlayerState.DrawPile.AddInternal(bottom, silent: true);

            await pencil.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.PlayerState.Hand.Cards.Contains(bottom) && bottom.IsUpgraded
                && pencil.TryModifyEnergyCostInCombat(bottom, 2m, out decimal discCost) && discCost == 1m,
                "DerridaMarginPencil must draw bottom card, upgrade it, and reduce its cost by 1 this turn.");

            f.PlayerState.Hand.RemoveInternal(bottom, silent: true);
            f.PlayerState.DiscardPile.AddInternal(bottom, silent: true);
            await pencil.AfterCardPlayed(ctx, new CardPlay
            {
                Card = bottom, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            await pencil.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            Check(f.PlayerState.DrawPile.Cards.Count >= 2 && ReferenceEquals(f.PlayerState.DrawPile.Cards[^1], bottom)
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ThornsPower>() == 6,
                "DerridaMarginPencil must move last played card to bottom of draw pile and grant 6 Thorns.");
        }
    }

    private static async Task CheckRousseauStoneVariantsAsync()
    {
        ModelDb.Inject(typeof(RousseauUncarvedStone));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.VulnerablePower));

        var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext();

        // 1. Equality: |Draw - Discard| <= 3 -> draw 1 + 4 Plating
        {
            var f = NewCombatFixture();
            var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
            Put(stone, "StoneVariantPayload", "equality");
            Put(stone, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stone });
            await stone.BeforeCombatStart();
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);

            CardModel d1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel d2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(d1, silent: true);
            f.PlayerState.DrawPile.AddInternal(d2, silent: true);
            int handBefore = f.PlayerState.Hand.Cards.Count;
            await stone.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.PlayerState.Hand.Cards.Count == handBefore + 1
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.PlatingPower>() == 4,
                "Rousseau Equality must draw 1 and grant 4 Plating when |Draw - Discard| <= 3.");
        }

        // 2. Labor: 0 energy at turn end -> next turn 5 Vigor + 5 Stretch
        {
            var f = NewCombatFixture();
            var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
            Put(stone, "StoneVariantPayload", "labor");
            Put(stone, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stone });
            await stone.BeforeCombatStart();
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            f.PlayerState.Energy = 0;
            await stone.AfterSideTurnEnd(ctx, CombatSide.Player, [f.Player.Creature]);
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await stone.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VigorPower>() == 5
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StretchPower>() == 5,
                "Rousseau Labor must grant 5 Vigor + 5 Stretch next turn when ending turn with 0 Energy.");
        }

        // 3. Iconoclast: first 2+ cost card -> 1 Vulnerable to all enemies + 4 Thorns
        {
            var f = NewCombatFixture();
            var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
            Put(stone, "StoneVariantPayload", "iconoclast");
            Put(stone, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stone });
            await stone.BeforeCombatStart();
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            CardModel bash = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.Bash))), f.Player);
            await stone.AfterCardPlayed(ctx, new CardPlay
            {
                Card = bash, Player = f.Player, Target = f.Enemy, ResultPile = PileType.Discard,
                Resources = new ResourceInfo { EnergySpent = 2, EnergyValue = 2, StarsSpent = 0, StarValue = 0 },
                IsAutoPlay = false, PlayIndex = 0, PlayCount = 1,
            });
            Check(f.Enemy.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.VulnerablePower>() == 1
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.ThornsPower>() == 4,
                "Rousseau Iconoclast must apply 1 Vulnerable to all enemies and grant 4 Thorns on first 2+ cost card.");
        }

        // 4. Empirical: before draw inspect top 2, discard 1 -> 1 Regen
        {
            var f = NewCombatFixture();
            var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
            Put(stone, "StoneVariantPayload", "empirical");
            Put(stone, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stone });
            await stone.BeforeCombatStart();
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            CardModel c1 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad))), f.Player);
            CardModel c2 = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.DrawPile.AddInternal(c1, silent: true);
            f.PlayerState.DrawPile.AddInternal(c2, silent: true);
            var method = typeof(RousseauUncarvedStone).GetMethod("HandleEmpiricalInspectAsync", Methods)!;
            CardModel? discarded = await (Task<CardModel?>)method.Invoke(stone, [ctx, f.Player, c1, false])!;
            Check(ReferenceEquals(discarded, c1) && f.PlayerState.DiscardPile.Cards.Contains(c1)
                && f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.RegenPower>() == 1,
                "Rousseau Empirical must discard 1 of top 2 cards and grant 1 Regen.");
        }

        // 5. Preparedness: combat start 1 Buffer + 6 Block; end turn retain 1 Skill
        {
            var f = NewCombatFixture();
            var stone = (RousseauUncarvedStone)ModelDb.Relic<RousseauUncarvedStone>().ToMutable();
            Put(stone, "StoneVariantPayload", "preparedness");
            Put(stone, "Owner", f.Player);
            Set(f.Player, "_relics", new List<RelicModel> { stone });
            await stone.BeforeCombatStart();
            await stone.BeforeSideTurnStart(ctx, CombatSide.Player, [f.Player.Creature], f.Combat);
            await stone.AfterPlayerTurnStart(ctx, f.Player);
            Check(f.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.BufferPower>() == 1
                && f.Player.Creature.Block == 6,
                "Rousseau Preparedness must grant 1 Buffer and 6 Block at combat start.");
            CardModel defend = f.Combat.CreateCard(ModelDb.GetById<CardModel>(ModelDb.GetId(typeof(MegaCrit.Sts2.Core.Models.Cards.DefendIronclad))), f.Player);
            f.PlayerState.Hand.AddInternal(defend, silent: true);
            var retainMethod = typeof(RousseauUncarvedStone).GetMethod("HandlePreparednessRetainAsync", Methods)!;
            CardModel? retained = await (Task<CardModel?>)retainMethod.Invoke(stone, [ctx, f.Player, defend, false])!;
            Check(ReferenceEquals(retained, defend) && defend.ShouldRetainThisTurn,
                "Rousseau Preparedness must retain chosen Skill until next turn.");
        }
    }
}
