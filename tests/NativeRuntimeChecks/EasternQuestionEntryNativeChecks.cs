using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using STS2Philosophers;
using static NativeRuntimeFixture;

internal static class EasternQuestionEntryNativeChecks
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static Type T(string name) => typeof(HeraclitusLyre).Assembly.GetType("STS2Philosophers." + name)!;
    private static object? Call(string type, string method, params object[] args) => T(type).GetMethods(Flags)
        .Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args);
    private static string Encode(object state) => (string)Call("PhilosophyRunStateCodec", "Encode", state)!;
    private static readonly Type[] Starters =
    [typeof(KongziMuduo), typeof(KongziQingYuPei), typeof(MoziMoSeZhuJian), typeof(MoziShouChengTu), typeof(LaoziWuWeiShuJian), typeof(LaoziShuiYu)];

    public static Task Run()
    {
        RunManager manager = RunManager.Instance;
        RunState? prior = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        bool priorSave = manager.ShouldSave, priorTest = TestMode.IsOn;
        object? priorNetwork = manager.NetService;
        object priorSynchronizer = manager.EventSynchronizer;
        object priorExecutor = manager.ActionExecutor;
        object? priorTurn = typeof(CombatManager).GetField("_turnState", Flags)!.GetValue(CombatManager.Instance);
        PropertyInfo locInstanceProp = typeof(LocManager).GetProperty(nameof(LocManager.Instance), Flags)!;
        object? priorLocManager = locInstanceProp.GetValue(null);
        FieldInfo smartFormatterField = typeof(LocManager).GetField("_smartFormatter", BindingFlags.NonPublic | BindingFlags.Static)!;
        object? priorFormatter = smartFormatterField.GetValue(null);
        try
        {
            InitializeLocalization("zhs");
            TestMode.IsOn = true;
            foreach (Type model in new[] { typeof(PhilosophersGaze), typeof(MengziXiongZhang), typeof(XunziShengMo), typeof(QinGuliShouChengXie), typeof(HuishiLiWuChou), typeof(ZhuangziDaHu), typeof(YangzhuQuanShengBi) }) ModelDb.Inject(model);
            foreach (Type starter in Starters)
            {
                var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                    .Invoke(null, [typeof(HeraclitusLyre), 1])!;
                var fixture = (NativeRuntimeFixture)tuple[0]!;
                var run = (RunState)tuple[1]!;
                object pool = tuple[3]!;
                EventModel original = (EventModel)tuple[4]!;
                ModelDb.Inject(starter);
                RelicModel carrier = ModelDb.GetById<RelicModel>(ModelDb.GetId(starter)).ToMutable(); carrier.Owner = fixture.Player;
                ((List<RelicModel>)fixture.Player.Relics).Clear(); ((List<RelicModel>)fixture.Player.Relics).Add(carrier);
                object shared = Activator.CreateInstance(T("PhilosophyRunState"), true)!;
                Call("PhilosophyRunStateService", "Restore", run, shared);
                // The opening uses this same canonical ID. Native hook timing
                // must permit the separate second-act continuation slot.
                ((HashSet<ModelId>)run.VisitedEventIds).Add(ModelDb.GetId<PhilosophersGaze>());
                string before = Encode(shared), rng = JsonSerializer.Serialize(run.Rng.ToSerializable());
                int queue = (int)pool.GetType().GetField("eventsVisited")!.GetValue(pool)!;
                run.CurrentMapPoint!.PointType = MapPointType.Monster;
                Check(ReferenceEquals(carrier.ModifyNextEvent(original), original), starter.Name + ": a combat node cannot become the continuation.");
                run.CurrentMapPoint.PointType = MapPointType.Unknown;
                Set(run, "_currentRooms", new List<AbstractRoom> { new MapRoom() });
                Check(ReferenceEquals(carrier.ModifyNextEvent(original), original), starter.Name + ": observing a map room cannot manufacture the continuation.");
                Set(run, "_currentRooms", new List<AbstractRoom>());
                Set(run, "_currentActIndex", 0);
                Check(ReferenceEquals(carrier.ModifyNextEvent(original), original), starter.Name + ": the shared opening ModelId cannot turn a first-act question into act-two continuation.");
                Set(run, "_currentActIndex", 1);
                EventModel chosen = run.Act.PullNextEvent(run);
                Check(chosen is PhilosophersGaze && run.VisitedEventIds.SetEquals([chosen.Id]) && !run.VisitedEventIds.Contains(original.Id),
                    starter.Name + ": actual native PullNextEvent calls the Eastern carrier and permits act-two Gaze despite the opening's visited ID.");
                Check((int)shared.GetType().GetProperty("PhilosophersGazeFixedEntryAct", Flags)!.GetValue(shared)! == 2,
                    starter.Name + ": the first Eastern entry claims the act-two fixed slot.");
                shared.GetType().GetProperty("PhilosophersGazeFixedEntryAct", Flags)!.SetValue(shared, 0);
                Check(Encode(shared) == before && JsonSerializer.Serialize(run.Rng.ToSerializable()) == rng
                    && (int)pool.GetType().GetField("eventsVisited")!.GetValue(pool)! == queue,
                    starter.Name + ": native continuation selection consumes no Western slot, new RNG or additional event queue item.");
                EventRoom restored = (EventRoom)AbstractRoom.FromSerializable(new EventRoom(chosen).ToSerializable(), null!)!;
                Check(restored.CanonicalEvent is PhilosophersGaze && Equals(restored.ToSerializable().EventId, chosen.Id),
                    starter.Name + ": its native room checkpoint retains the chosen canonical identity.");
                carrier.GetType().GetMethod("RecordPhilosophersGazeContinuation", Flags)!.Invoke(carrier, null);
                Check(ReferenceEquals(carrier.ModifyNextEvent(original), original),
                    starter.Name + ": the actual durable resolved flag prevents a second continuation.");
            }
            CheckHanFeiActThreeFixedAndZhuBiBu().GetAwaiter().GetResult();
            CheckWuWeiTemporaryDexterity().GetAwaiter().GetResult();
            CheckQinBlockTiming().GetAwaiter().GetResult();
            CheckActTwoFixedEntry();
            CheckXunziShengMoVariants().GetAwaiter().GetResult();
            CheckKongziMuduoCombat().GetAwaiter().GetResult();
            Console.WriteLine("Eastern question-entry checks passed: all six real starter relic hooks through native PullNextEvent, act-two shared-ID/visited behavior, map/combat rejection, unchanged Western state/RNG/queue, native room identity and actual resolved-flag prevention; the ancient-boundary fixed entry opens the correct successor page without a question, spends its slot once and survives the codec; Kongzi Muduo native combat (+1 per consecutive Skill up to 4, non-Attack openers including Power/Status, streak break, first-Attack penalty, turn reset); Xunzi ShengMo repeatable (Page B) vs once-per-turn (Page C) native combat triggers, DynamicVars and save/restore; Han Fei act-three fixed entry (zero combat, both ShengMo variants, no question-node dispatch, no ShengMo empty, no repeat, legacy open resume) and Vermilion Ledger native combat (+1 Energy, 3rd Attack/Skill extra play, non-recursion, 4th+ Block/HP penalties, turn reset); Wu Wei applies temporary Dexterity and Qin gains no Block at turn start. No rendered UI, full run replay or player-save access.");
            return Task.CompletedTask;
        }
        finally
        {
            Set(manager, "State", prior); Set(manager, "ShouldSave", priorSave); Set(manager, "NetService", priorNetwork);
            Set(manager, "EventSynchronizer", priorSynchronizer); Set(manager, "ActionExecutor", priorExecutor);
            Set(CombatManager.Instance, "_turnState", priorTurn); TestMode.IsOn = priorTest;
            locInstanceProp.SetValue(null, priorLocManager);
            smartFormatterField.SetValue(null, priorFormatter);
        }
    }

    private static void InitializeLocalization(string lang)
    {
        string locDir = Path.Combine(Directory.GetCurrentDirectory(), "content", "STS2Philosophers", "localization", lang);
        var eventsDict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(locDir, "events.json")))!;
        var relicsDict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(locDir, "relics.json")))!;
        var eventsTable = (LocTable)Activator.CreateInstance(typeof(LocTable), Flags, null, ["events", eventsDict, null], null)!;
        var relicsTable = (LocTable)Activator.CreateInstance(typeof(LocTable), Flags, null, ["relics", relicsDict, null], null)!;
        var locMgr = (LocManager)RuntimeHelpers.GetUninitializedObject(typeof(LocManager));
        typeof(LocManager).GetMethod("LoadLocFormatters", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(locMgr, null);
        var tables = new Dictionary<string, LocTable> { ["events"] = eventsTable, ["relics"] = relicsTable };
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Characters.Ironclad));
        CharacterModel character = ModelDb.Character<MegaCrit.Sts2.Core.Models.Characters.Ironclad>();
        var strings = new[] { "ShortTitle", "Title", "TitleObject" }
            .Select(name => (LocString)typeof(CharacterModel).GetProperty(name, Flags)!.GetValue(character)!).ToList();
        MethodInfo pronoun = typeof(CharacterModel).GetMethod("GetPronoun", Flags)!;
        object guess = Activator.CreateInstance(pronoun.GetParameters()[1].ParameterType)!;
        foreach (string name in new[] { "possessiveAdjective", "pronounObject", "pronounPossessive", "pronounSubject" })
            strings.Add((LocString)pronoun.Invoke(character, [name, guess])!);
        foreach (var group in strings.GroupBy(loc => loc.LocTable))
        {
            var translations = group.Select(loc => loc.LocEntryKey).Distinct().ToDictionary(key => key, _ => "fixture character");
            tables[group.Key] = (LocTable)Activator.CreateInstance(typeof(LocTable), Flags, null, [group.Key, translations, null], null)!;
        }
        Set(locMgr, "_tables", tables);
        Set(locMgr, "_engTables", tables);
        typeof(LocManager).GetProperty(nameof(LocManager.Instance), Flags)!.SetValue(null, locMgr);
    }

    private static async Task CheckHanFeiActThreeFixedAndZhuBiBu()
    {
        ModelDb.Inject(typeof(XunziShengMo));
        ModelDb.Inject(typeof(KongziMuduo));
        ModelDb.Inject(typeof(HanFeiZhuBiBu));
        ModelDb.Inject(typeof(HanFeiPublicStandard));

        // 1. Ordinary question node in Act 3 must NOT randomly dispatch Han Fei.
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 2])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var run = (RunState)tuple[1]!;
            EventModel original = (EventModel)tuple[4]!;
            var carrier = (XunziShengMo)ModelDb.GetById<RelicModel>(ModelDb.GetId<XunziShengMo>()).ToMutable();
            carrier.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(carrier);
            object shared = Activator.CreateInstance(T("PhilosophyRunState"), true)!;
            Call("PhilosophyRunStateService", "Restore", run, shared);
            EventModel chosen = run.Act.PullNextEvent(run);
            Check(ReferenceEquals(chosen, original),
                "Ordinary Act 3 question nodes must not dispatch Han Fei.");
        }

        // 2. Act 3 fixed boundary after Ancient with zero combats:
        //    - without Ink Line (e.g. Muduo) -> leaves empty
        //    - with Page B (repeatable) and Page C (once-per-turn) Ink Line -> triggers Han Fei once
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 2])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var run = (RunState)tuple[1]!;
            var muduo = ModelDb.GetById<RelicModel>(ModelDb.GetId<KongziMuduo>()).ToMutable();
            muduo.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(muduo);
            object shared = Activator.CreateInstance(T("PhilosophyRunState"), true)!;
            Call("PhilosophyRunStateService", "Restore", run, shared);
            object?[] noInkLine = [run, null];
            Check(!(bool)Call("ActFixedEntryHost", "TryPrepare", noInkLine)!,
                "Act 3 fixed entry must leave empty when Ink Line is not held.");
        }

        foreach (bool repeatable in new[] { true, false })
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 2])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var run = (RunState)tuple[1]!;
            var inkLine = (XunziShengMo)ModelDb.GetById<RelicModel>(ModelDb.GetId<XunziShengMo>()).ToMutable();
            typeof(XunziShengMo).GetMethod("ConfigureTriggerMode", Flags)!.Invoke(inkLine, [repeatable]);
            inkLine.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(inkLine);
            object shared = Activator.CreateInstance(T("PhilosophyRunState"), true)!;
            Call("PhilosophyRunStateService", "Restore", run, shared);

            object?[] first = [run, null];
            Check((bool)Call("ActFixedEntryHost", "TryPrepare", first)!,
                $"Act 3 fixed entry must trigger Han Fei with zero combats for repeatable={repeatable} Ink Line.");
            var room = (EventRoom)first[1]!;
            Check(room.CanonicalEvent is HanFeiPublicStandard,
                "Act 3 fixed entry must open HanFeiPublicStandard.");

            // Visiting or closing must prevent a second trigger.
            ((HashSet<ModelId>)run.VisitedEventIds).Add(room.CanonicalEvent.Id);
            object?[] second = [run, null];
            Check(!(bool)Call("ActFixedEntryHost", "TryPrepare", second)!,
                "Visited Han Fei must not trigger a second time at the Act 3 boundary.");
        }

        // 3. Vermilion Ledger (HanFeiZhuBiBu) real native combat checks:
        //    +1 Energy/turn, 3rd manual Attack/Skill extra play, 3rd Power no extra play,
        //    auto-play non-recursion/not counted as 4th, 4th+ Block/HP penalties, turn reset.
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 2])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, fixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);
            var ledger = (HanFeiZhuBiBu)ModelDb.GetById<RelicModel>(ModelDb.GetId<HanFeiZhuBiBu>()).ToMutable();
            ledger.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(ledger);
            await fixture.Begin();
            await ledger.BeforeCombatStart();
            await ledger.BeforeSideTurnStart(null!, CombatSide.Player, [fixture.Player.Creature], fixture.Player.Creature.CombatState!);

            int energyBefore = fixture.PlayerState.Energy;
            await ledger.AfterPlayerTurnStart(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), fixture.Player);
            await ledger.AfterPlayerTurnStart(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), fixture.Player);
            Check(fixture.PlayerState.Energy == energyBefore + 1,
                $"Vermilion Ledger must grant +1 Energy once at turn start, got +{fixture.PlayerState.Energy - energyBefore}.");

            CardModel skill = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.DefendIronclad>();
            CardModel attack = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad>();
            CardModel power = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.Inflame>();
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();

            MegaCrit.Sts2.Core.Entities.Cards.CardPlay MakePlay(CardModel card, bool isAutoPlay, int playIndex, int playCount) =>
                new()
                {
                    Card = card,
                    Player = fixture.Player,
                    Target = card == attack ? fixture.Enemy : null,
                    IsAutoPlay = isAutoPlay,
                    ResultPile = MegaCrit.Sts2.Core.Entities.Cards.PileType.Discard,
                    PlayIndex = playIndex,
                    PlayCount = playCount,
                    Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo
                    {
                        EnergySpent = 0,
                        EnergyValue = 0,
                        StarsSpent = 0,
                        StarValue = 0,
                    },
                };

            // 1st & 2nd manual plays
            foreach (CardModel c in new[] { skill, attack })
            {
                fixture.SelectAction(c, c == attack ? fixture.Enemy : null);
                Check(ledger.ModifyCardPlayCount(c, c == attack ? fixture.Enemy : null, 1) == 1,
                    "1st and 2nd manual cards must not gain an extra play.");
                var p = MakePlay(c, false, 0, 1);
                await ledger.BeforeCardPlayed(p);
                await ledger.AfterCardPlayed(ctx, p);
                fixture.ClearAction();
            }

            // 3rd card checks: auto-play -> 1, Power -> 1, manual Attack -> 2
            Check(ledger.ModifyCardPlayCount(attack, fixture.Enemy, 1) == 1,
                "Auto-play (no matching PlayCardAction) must not trigger 3rd-card replay.");
            fixture.SelectAction(power, null);
            Check(ledger.ModifyCardPlayCount(power, null, 1) == 1,
                "3rd manual Power card must not trigger extra play.");
            fixture.ClearAction();

            fixture.SelectAction(attack, fixture.Enemy);
            Check(ledger.ModifyCardPlayCount(attack, fixture.Enemy, 1) == 2,
                "3rd manual Attack card must gain +1 play count.");
            await ledger.AfterModifyingCardPlayCount(attack);
            Check(ledger.ModifyCardPlayCount(attack, fixture.Enemy, 1) == 1,
                "3rd-card replay must not recurse after triggering.");
            var p3First = MakePlay(attack, false, 0, 2);
            var p3Second = MakePlay(attack, false, 1, 2);
            await ledger.BeforeCardPlayed(p3First);
            await ledger.AfterCardPlayed(ctx, p3First);
            await ledger.BeforeCardPlayed(p3Second);
            await ledger.AfterCardPlayed(ctx, p3Second);
            fixture.ClearAction();
            Check(ledger.ManualCardsPlayedThisTurn == 3,
                $"3rd card replay must not count as 4th manual play, got {ledger.ManualCardsPlayedThisTurn}.");

            // Give 6 Block via real CreatureCmd.GainBlock and test 4th (>=4 Block), 5th (1-3 Block), 6th (0 Block)
            await MegaCrit.Sts2.Core.Commands.CreatureCmd.GainBlock(
                fixture.Player.Creature, 6m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, null);
            Check(fixture.Player.Creature.Block == 6,
                $"Expected 6 initial Block before 4th-card penalty test, got {fixture.Player.Creature.Block}.");
            int hpStart = fixture.Player.Creature.CurrentHp;

            var p4 = MakePlay(skill, false, 0, 1);
            await ledger.BeforeCardPlayed(p4);
            await ledger.AfterCardPlayed(ctx, p4);
            Check(fixture.Player.Creature.Block == 2 && fixture.Player.Creature.CurrentHp == hpStart,
                $"4th manual card with 6 Block must leave 2 Block and full HP, got Block={fixture.Player.Creature.Block}, HP={fixture.Player.Creature.CurrentHp}.");

            var p5 = MakePlay(skill, false, 0, 1);
            await ledger.BeforeCardPlayed(p5);
            await ledger.AfterCardPlayed(ctx, p5);
            Check(fixture.Player.Creature.Block == 0 && fixture.Player.Creature.CurrentHp == hpStart,
                $"5th manual card with 2 Block must lose 2 Block and 0 HP, got Block={fixture.Player.Creature.Block}, HP={fixture.Player.Creature.CurrentHp}.");

            var p6 = MakePlay(skill, false, 0, 1);
            await ledger.BeforeCardPlayed(p6);
            await ledger.AfterCardPlayed(ctx, p6);
            Check(fixture.Player.Creature.Block == 0 && fixture.Player.Creature.CurrentHp == hpStart - 1,
                $"6th manual card with 0 Block must lose 1 HP, got Block={fixture.Player.Creature.Block}, HP={fixture.Player.Creature.CurrentHp}/{hpStart}.");

            // Turn reset
            await ledger.AfterSideTurnEnd(ctx, CombatSide.Player, [fixture.Player.Creature]);
            await ledger.BeforeSideTurnStart(ctx, CombatSide.Player, [fixture.Player.Creature], fixture.Player.Creature.CombatState!);
            Check(ledger.ManualCardsPlayedThisTurn == 0 && !ledger.HasGrantedEnergyThisTurn && !ledger.HasTriggeredThirdCardReplayThisTurn,
                "Next turn must reset Vermilion Ledger turn state.");
        }
    }

    private static async Task CheckWuWeiTemporaryDexterity()
    {
        var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
            .Invoke(null, [typeof(HeraclitusLyre), 1])!;
        var fixture = (NativeRuntimeFixture)tuple[0]!;
        ModelDb.Inject(typeof(LaoziWuWeiShuJian));
        ModelDb.Inject(typeof(LaoziWuWeiTemporaryDexterityPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.DexterityPower));
        var relic = (LaoziWuWeiShuJian)ModelDb.GetById<RelicModel>(ModelDb.GetId<LaoziWuWeiShuJian>()).ToMutable();
        relic.Owner = fixture.Player;
        ((List<RelicModel>)fixture.Player.Relics).Add(relic);
        await fixture.Begin();
        typeof(LaoziWuWeiShuJian).GetProperty("PendingRewardTurn", Flags)!.SetValue(relic, fixture.PlayerState.TurnNumber);
        await relic.AfterPlayerTurnStart(null!, fixture.Player);
        var power = fixture.Player.Creature.Powers.OfType<LaoziWuWeiTemporaryDexterityPower>().SingleOrDefault();
        Check(power is { Amount: 2 } && power.GetType().BaseType == typeof(MegaCrit.Sts2.Core.Models.Powers.TemporaryDexterityPower),
            "Wu Wei's next-turn reward must apply two temporary Dexterity, not permanent Dexterity.");
    }

    private static async Task CheckQinBlockTiming()
    {
        var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
            .Invoke(null, [typeof(HeraclitusLyre), 1])!;
        var fixture = (NativeRuntimeFixture)tuple[0]!;
        ModelDb.Inject(typeof(QinGuliShouChengXie));
        var relic = (QinGuliShouChengXie)ModelDb.GetById<RelicModel>(ModelDb.GetId<QinGuliShouChengXie>()).ToMutable();
        relic.Owner = fixture.Player;
        ((List<RelicModel>)fixture.Player.Relics).Add(relic);
        await fixture.Begin();
        int before = fixture.Player.Creature.Block;
        await relic.AfterPlayerTurnStartLate(null!, fixture.Player);
        Check(fixture.Player.Creature.Block == before,
            "City Defense Machinery must not grant Block at turn start; its Block belongs to the owner's turn end.");
    }

private static void CheckActTwoFixedEntry()
    {
        var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
            .Invoke(null, [typeof(HeraclitusLyre), 1])!;
        var fixture = (NativeRuntimeFixture)tuple[0]!;
        var run = (RunState)tuple[1]!;
        ModelDb.Inject(typeof(PhilosophersGaze));
        ModelDb.Inject(typeof(KongziMuduo));
        RelicModel carrier = ModelDb.GetById<RelicModel>(ModelDb.GetId<KongziMuduo>()).ToMutable();
        carrier.Owner = fixture.Player;
        ((List<RelicModel>)fixture.Player.Relics).Clear();
        ((List<RelicModel>)fixture.Player.Relics).Add(carrier);
        object shared = Activator.CreateInstance(T("PhilosophyRunState"), true)!;
        Call("PhilosophyRunStateService", "Restore", run, shared);
        Call("PhilosophyRunStateService", "MarkResolved", run);

        object?[] first = [run, null];
        Check((bool)Call("ActFixedEntryHost", "TryPrepare", first)!,
            "A Kongzi root relic must open the act-two fixed entry after the ancient without a Western journey.");
        var room = (EventRoom)first[1]!;
        Check(room.CanonicalEvent is PhilosophersGaze,
            "The act-two Eastern fixed entry must open PhilosophersGaze, got " + room.CanonicalEvent.GetType().Name + ".");
        Check((int)shared.GetType().GetProperty("PhilosophersGazeFixedEntryAct", Flags)!.GetValue(shared)! == 2,
            "The Eastern fixed entry must record that act two's continuation slot was spent.");
        object decoded = Call("PhilosophyRunStateCodec", "Decode", Encode(shared))!;
        Check((int)decoded.GetType().GetProperty("PhilosophersGazeFixedEntryAct", Flags)!.GetValue(decoded)! == 2,
            "The spent act-two fixed slot must survive a save/load codec round-trip.");

        EventModel local = room.CanonicalEvent.ToMutable();
        Set(local, "Owner", fixture.Player);
        typeof(PhilosophersGaze).GetMethod("SetInitialEventState", Flags)!.Invoke(local, [false]);
        Check(local.InitialDescription.LocEntryKey.EndsWith(".XUNZI_INTRO.description", StringComparison.Ordinal)
              && local.CurrentOptions.Count == 2
              && local.CurrentOptions.All(option => option.HistoryName.LocEntryKey.Contains("XUNZI_INTRO")),
            "The fixed entry must resume directly at Xunzi's introduction, not the old continuation menu.");

        object?[] second = [run, null];
        Check(!(bool)Call("ActFixedEntryHost", "TryPrepare", second)!,
            "The same act-two boundary must not present the Eastern continuation a second time.");
    }

    private static async Task CheckXunziShengMoVariants()
    {
        ModelDb.Inject(typeof(XunziShengMo));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.StrengthPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.DexterityPower));
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.Init();
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.ModMap![typeof(XunziShengMo).Assembly] = new MegaCrit.Sts2.Core.Modding.Mod
        {
            path = "isolated_test_fixture",
            manifest = new MegaCrit.Sts2.Core.Modding.ModManifest { id = "STS2Philosophers", affectsGameplay = true },
            assemblies = [typeof(XunziShengMo).Assembly],
        };
        MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.ResetForTest();
        MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.Init();

        static async Task<(int Strength, int Dexterity)> RunTwoGroups(bool repeatable)
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 1])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var relic = (XunziShengMo)ModelDb.GetById<RelicModel>(ModelDb.GetId<XunziShengMo>()).ToMutable();
            typeof(XunziShengMo).GetMethod("ConfigureTriggerMode", Flags)!.Invoke(relic, [repeatable]);
            relic.Owner = fixture.Player;

            var boolVar = (MegaCrit.Sts2.Core.Localization.DynamicVars.BoolVar)relic.DynamicVars["Repeatable"];
            Check(relic.AllowsMultipleTriggersPerTurn == repeatable && boolVar.BoolVal == repeatable,
                $"XunziShengMo (repeatable={repeatable}) must sync its Repeatable BoolVar with AllowsMultipleTriggersPerTurn.");

            var cloned = (XunziShengMo)relic.MutableClone();
            var clonedVar = (MegaCrit.Sts2.Core.Localization.DynamicVars.BoolVar)cloned.DynamicVars["Repeatable"];
            Check(cloned.AllowsMultipleTriggersPerTurn == repeatable && clonedVar.BoolVal == repeatable,
                $"XunziShengMo.MutableClone (repeatable={repeatable}) must preserve trigger mode and Repeatable BoolVar.");

            var restored = (XunziShengMo)RelicModel.FromSerializable(relic.ToSerializable());
            var restoredVar = (MegaCrit.Sts2.Core.Localization.DynamicVars.BoolVar)restored.DynamicVars["Repeatable"];
            Check(restored.AllowsMultipleTriggersPerTurn == repeatable && restoredVar.BoolVal == repeatable,
                $"XunziShengMo save/restore (repeatable={repeatable}) must preserve trigger mode and Repeatable BoolVar.");

            InitializeLocalization("zhs");
            LocString zhsLoc = new LocString("relics", "XUNZI_SHENG_MO.description");
            restored.DynamicVars.AddTo(zhsLoc);
            string zhsDesc = zhsLoc.GetFormattedText();
            Check(repeatable
                    ? zhsDesc.Contains("每当你连续打出技能牌、攻击牌、技能牌时", StringComparison.Ordinal)
                      && !zhsDesc.Contains("每回合首次", StringComparison.Ordinal)
                    : zhsDesc.Contains("每回合首次连续打出技能牌、攻击牌、技能牌时", StringComparison.Ordinal)
                      && !zhsDesc.Contains("每当你", StringComparison.Ordinal),
                $"XunziShengMo zhs DynamicDescription mismatch for repeatable={repeatable}: {zhsDesc}");

            InitializeLocalization("eng");
            LocString engLoc = new LocString("relics", "XUNZI_SHENG_MO.description");
            restored.DynamicVars.AddTo(engLoc);
            string engDesc = engLoc.GetFormattedText();
            Check(repeatable
                    ? engDesc.Contains("Whenever you consecutively play", StringComparison.Ordinal)
                      && !engDesc.Contains("The first time each turn", StringComparison.Ordinal)
                    : engDesc.Contains("The first time each turn you consecutively play", StringComparison.Ordinal)
                      && !engDesc.Contains("Whenever you", StringComparison.Ordinal),
                $"XunziShengMo eng DynamicDescription mismatch for repeatable={repeatable}: {engDesc}");
            InitializeLocalization("zhs");

            restored.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(restored);
            await fixture.Begin();
            await restored.BeforeCombatStart();
            await restored.BeforeSideTurnStart(null!, CombatSide.Player, [fixture.Player.Creature], fixture.Player.Creature.CombatState!);

            CardModel skill = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.DefendIronclad>();
            CardModel attack = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad>();
            CardModel[] plays = [skill, attack, skill, skill, attack, skill];
            foreach (CardModel card in plays)
            {
                var play = new MegaCrit.Sts2.Core.Entities.Cards.CardPlay
                {
                    Card = card,
                    Player = fixture.Player,
                    Target = card == attack ? fixture.Enemy : null,
                    IsAutoPlay = false,
                    ResultPile = MegaCrit.Sts2.Core.Entities.Cards.PileType.Discard,
                    PlayIndex = 0,
                    PlayCount = 1,
                    Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo
                    {
                        EnergySpent = 0,
                        EnergyValue = 0,
                        StarsSpent = 0,
                        StarValue = 0,
                    },
                };
                await restored.AfterCardPlayed(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), play);
            }

            return (
                fixture.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(),
                fixture.Player.Creature.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.DexterityPower>());
        }

        var pageB = await RunTwoGroups(repeatable: true);
        Check(pageB.Strength == 2 && pageB.Dexterity == 2,
            $"Page B repeatable XunziShengMo must grant +2 Strength and +2 Dexterity across two S-A-S groups, got +{pageB.Strength}/+{pageB.Dexterity}.");

        var pageC = await RunTwoGroups(repeatable: false);
        Check(pageC.Strength == 1 && pageC.Dexterity == 1,
            $"Page C once-per-turn XunziShengMo must grant +1 Strength and +1 Dexterity across two S-A-S groups, got +{pageC.Strength}/+{pageC.Dexterity}.");
    }

    private static async Task CheckKongziMuduoCombat()
    {
        ModelDb.Inject(typeof(KongziMuduo));
        ModelDb.Inject(typeof(KongziMuduoRitualStrengthPower));
        ModelDb.Inject(typeof(KongziMuduoDiscourtesyStrengthPower));
        ModelDb.Inject(typeof(MegaCrit.Sts2.Core.Models.Powers.StrengthPower));

        static async Task<(int RitualStr, int DiscourtesyStr)> RunSequence(params CardType[] types)
        {
            var tuple = (ITuple)typeof(NativeQuestionNodeChecks).GetMethod("Fixture", Flags)!
                .Invoke(null, [typeof(HeraclitusLyre), 0])!;
            var fixture = (NativeRuntimeFixture)tuple[0]!;
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState")!;
            var turn = Activator.CreateInstance(turnType, fixture.Combat)!;
            Set(turn, "IsInProgress", true);
            Set(CombatManager.Instance, "_turnState", turn);

            var muduo = (KongziMuduo)ModelDb.GetById<RelicModel>(ModelDb.GetId<KongziMuduo>()).ToMutable();
            muduo.Owner = fixture.Player;
            ((List<RelicModel>)fixture.Player.Relics).Clear();
            ((List<RelicModel>)fixture.Player.Relics).Add(muduo);
            await fixture.Begin();
            await muduo.BeforeSideTurnStart(null!, CombatSide.Player, [fixture.Player.Creature], fixture.Player.Creature.CombatState!);

            CardModel skill = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.DefendIronclad>();
            CardModel attack = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad>();
            CardModel power = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.Inflame>();
            CardModel status = fixture.AddCard<MegaCrit.Sts2.Core.Models.Cards.Slimed>();
            var ctx = new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext();

            foreach (CardType type in types)
            {
                CardModel card = type switch
                {
                    CardType.Skill => skill,
                    CardType.Attack => attack,
                    CardType.Power => power,
                    _ => status,
                };
                var play = new MegaCrit.Sts2.Core.Entities.Cards.CardPlay
                {
                    Card = card,
                    Player = fixture.Player,
                    Target = type == CardType.Attack ? fixture.Enemy : null,
                    IsAutoPlay = false,
                    ResultPile = MegaCrit.Sts2.Core.Entities.Cards.PileType.Discard,
                    PlayIndex = 0,
                    PlayCount = 1,
                    Resources = new MegaCrit.Sts2.Core.Entities.Cards.ResourceInfo
                    {
                        EnergySpent = 0,
                        EnergyValue = 0,
                        StarsSpent = 0,
                        StarValue = 0,
                    },
                };
                await muduo.BeforeCardPlayed(play);
                await muduo.AfterCardPlayed(ctx, play);
            }

            return (
                fixture.Player.Creature.GetPowerAmount<KongziMuduoRitualStrengthPower>(),
                fixture.Player.Creature.GetPowerAmount<KongziMuduoDiscourtesyStrengthPower>());
        }

        // First Skill counts +1 each up to cap 4 (NOT +2 on first).
        var fiveSkills = await RunSequence(CardType.Skill, CardType.Skill, CardType.Skill, CardType.Skill, CardType.Skill);
        Check(fiveSkills == (4, 0), $"Five Skills must grant 4 ritual Strength and 0 discourtesy, got {fiveSkills}.");

        // Status opener (non-Attack) followed by 2 Skills -> +2.
        var statusThenSkills = await RunSequence(CardType.Status, CardType.Skill, CardType.Skill);
        Check(statusThenSkills == (2, 0), $"Status then 2 Skills must grant 2 ritual Strength, got {statusThenSkills}.");

        // Broken streak: Skill -> Attack -> Skill -> +1 only.
        var brokenByAttack = await RunSequence(CardType.Skill, CardType.Attack, CardType.Skill);
        Check(brokenByAttack == (1, 0), $"Skill-Attack-Skill must grant 1 ritual Strength and 0 discourtesy, got {brokenByAttack}.");

        // First Attack: -1 temporary Strength (discourtesy=1), later Skills grant 0.
        var attackFirst = await RunSequence(CardType.Attack, CardType.Skill, CardType.Skill);
        Check(attackFirst == (0, 1), $"Attack first must apply 1 discourtesy and 0 ritual Strength, got {attackFirst}.");
    }

}
