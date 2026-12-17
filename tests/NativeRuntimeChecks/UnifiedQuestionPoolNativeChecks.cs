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
        Set(fixture.Combat, "RunState", run);
        PoolMap map = new();
        Set(run, "Map", map);
        Set(run, "_visitedMapCoords", new List<MapCoord> { map.Point.coord });
        Set(run, "_mapPointHistory", Enumerable.Range(0, actIndex + 1).Select(_ => new List<MapPointHistoryEntry>
        {
            new() { MapPointType = MapPointType.Monster, Rooms = [new() { RoomType = RoomType.Monster }] },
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
            Task TriggerPlay(CardModel c)
            {
                if (c.Pile?.Type == PileType.Hand)
                {
                    combatFixture.PlayerState.Hand.RemoveInternal(c, silent: true);
                    combatFixture.PlayerState.DiscardPile.AddInternal(c, silent: true);
                }
                return subKey.AfterCardPlayed(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(),
                    new CardPlay { Player = combatFixture.Player, Card = c, IsAutoPlay = false,
                        Target = null, ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1,
                        Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo
                        {
                            EnergySpent = 1, EnergyValue = 1, StarsSpent = 0, StarValue = 0,
                        } });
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
            // 1st subsequent same-type card (atk2) -> returns exact atk2 to hand, 0-cost ONLY on atk2, +6 Block
            await TriggerPlay(atk2);
            Check(combatFixture.Player.Creature.Block == block0 + 6,
                $"Bolt Sub-Key must grant 6 Block on first same-type match, got {combatFixture.Player.Creature.Block - block0}.");
            Check(combatFixture.PlayerState.Hand.Cards.Any(h => ReferenceEquals(h, atk2)),
                "Bolt Sub-Key must return exact matching card from DiscardPile to Hand.");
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
        }
    }
}
