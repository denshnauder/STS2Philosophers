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
        BuildRun(Type relicType, int actIndex, int vanillaCount, string seed = "205205205")
    {
        Set(RunManager.Instance, "State", null);
        NativeRuntimeFixture fixture = new(relicType);
        Set(CombatManager.Instance, "_turnState", null);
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

    public static Task Run()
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
        return Task.CompletedTask;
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
}
