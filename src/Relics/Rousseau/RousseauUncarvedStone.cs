using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class RousseauUncarvedStone : WesternPracticeRelic
{
    public override MegaCrit.Sts2.Core.Localization.LocString Title
    {
        get
        {
            var title = base.Title;
            DynamicVars.AddTo(title);
            return title;
        }
    }

    protected override string ProblemId => "HISTORY_AND_POWER";
    protected override string ResourceName => "rousseau_uncarved_stone";

    private const string TitleSuffixVarName = "StoneTitleSuffix";
    private const string EffectBodyVarName = "StoneEffectBody";

    private RousseauUncarvedStoneState _stoneState = new();
    private string _stoneVariantPayload = string.Empty;
    private HashSet<CardPlay>? _stoneCallbacks;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string StoneVariantPayload
    {
        get => _stoneVariantPayload;
        private set
        {
            AssertMutable();
            _stoneVariantPayload = RousseauUncarvedStoneState.EncodeVariant(
                RousseauUncarvedStoneState.ParseVariant(value));
            SyncStoneDynamicVars();
        }
    }

    internal RousseauStoneVariant ResolveVariant() =>
        RousseauUncarvedStoneState.ParseVariant(_stoneVariantPayload);

    internal void ConfigureVariant(RousseauStoneVariant variant)
    {
        AssertMutable();
        _stoneVariantPayload = RousseauUncarvedStoneState.EncodeVariant(variant);
        SyncStoneDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        if (_preparation is not null && MachiavelliCombatPreparationState.TryRestore(_preparation.Encode(), out var copy_preparation))
            _preparation = copy_preparation;
        _stoneState = _stoneState.CopyForRelic();
        if (_stoneCallbacks is not null) _stoneCallbacks = new(_stoneCallbacks, _stoneCallbacks.Comparer);
        SyncStoneDynamicVars();
    }

    private void SyncStoneDynamicVars()
    {
        if (!IsMutable) return;
        RousseauStoneVariant variant = ResolveVariant();
        string suffixKey = variant switch
        {
            RousseauStoneVariant.Equality => "ROUSSEAU_UNCARVED_STONE.equality.suffix",
            RousseauStoneVariant.Labor => "ROUSSEAU_UNCARVED_STONE.labor.suffix",
            RousseauStoneVariant.Iconoclast => "ROUSSEAU_UNCARVED_STONE.iconoclast.suffix",
            RousseauStoneVariant.Empirical => "ROUSSEAU_UNCARVED_STONE.empirical.suffix",
            RousseauStoneVariant.Preparedness => "ROUSSEAU_UNCARVED_STONE.preparedness.suffix",
            _ => string.Empty,
        };
        string bodyKey = variant switch
        {
            RousseauStoneVariant.Equality => "ROUSSEAU_UNCARVED_STONE.equality.body",
            RousseauStoneVariant.Labor => "ROUSSEAU_UNCARVED_STONE.labor.body",
            RousseauStoneVariant.Iconoclast => "ROUSSEAU_UNCARVED_STONE.iconoclast.body",
            RousseauStoneVariant.Empirical => "ROUSSEAU_UNCARVED_STONE.empirical.body",
            RousseauStoneVariant.Preparedness => "ROUSSEAU_UNCARVED_STONE.preparedness.body",
            _ => "ROUSSEAU_UNCARVED_STONE.legacy.body",
        };
        try
        {
            if (DynamicVars.TryGetValue(TitleSuffixVarName, out DynamicVar? suffix) && suffix is StringVar sv)
                sv.StringValue = suffixKey.Length > 0 ? new LocString("relics", suffixKey).GetRawText() : string.Empty;
            if (DynamicVars.TryGetValue(EffectBodyVarName, out DynamicVar? body) && body is StringVar bv)
                bv.StringValue = new LocString("relics", bodyKey).GetRawText();
        }
        catch
        {
            // Headless runtime checks without a loaded LocManager skip UI text sync.
        }
    }

    internal bool CanOfferMachiavelli => IsMutable && Owner is not null && IsSoleDoctrine;
    internal bool CanOfferBacon => CanOfferMachiavelli;
    private MachiavelliCombatPreparationState? _preparation;
    private string? _invalidPreparationPayload;
    private MachiavelliCombatPreparationState Preparation => _preparation ??= MachiavelliCombatPreparationState.Create();
    protected override bool UseConventionDiscount => ResolveVariant() == RousseauStoneVariant.None && !TryGetPreparation(out _);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string MachiavelliPreparationPayload
    {
        get => _invalidPreparationPayload ?? _preparation?.Encode() ?? string.Empty;
        private set
        {
            AssertMutable();
            if (MachiavelliCombatPreparationState.TryRestore(value, out var restored))
            {
                _preparation = restored; _invalidPreparationPayload = null;
            }
            else _invalidPreparationPayload = value;
        }
    }

    public override int DisplayAmount
    {
        get
        {
            if (ResolveVariant() != RousseauStoneVariant.None) return base.DisplayAmount;
            if (!TryGetPreparation(out _) || !TryCombatKey(out string key)) return base.DisplayAmount;
            if (_invalidPreparationPayload is not null) return 0;
            int counter = _preparation?.Counter(key) ?? 2;
            int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
            return turn > 2 || turn > 1 && counter == 2 ? 0 : counter;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (ResolveVariant() != RousseauStoneVariant.None) return base.ExtraHoverTips;
            if (!TryGetPreparation(out var preparation)) return base.ExtraHoverTips;
            string branch = _invalidPreparationPayload is not null ? "unavailable" : preparation.ToString().ToLowerInvariant();
            return [new HoverTip(new LocString("relics", $"ROUSSEAU_UNCARVED_STONE.machiavelli.{branch}.title"),
                new LocString("relics", $"ROUSSEAU_UNCARVED_STONE.machiavelli.{branch}.description"))];
        }
    }

    public override Task BeforeCombatStart()
    {
        _stoneState.BeginCombat();
        _stoneCallbacks = null;
        return base.BeforeCombatStart();
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _stoneState.BeginCombat();
        _stoneCallbacks = null;
        return base.AfterCombatEnd(room);
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _stoneState.BeginTurn();
            _stoneCallbacks = null;
        }
        return base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        await base.BeforeHandDraw(player, choiceContext, combatState);
        if (ResolveVariant() == RousseauStoneVariant.Empirical)
            await HandleEmpiricalInspectAsync(choiceContext, player);
    }

    internal async Task<CardModel?> HandleEmpiricalInspectAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedToDiscard = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() != RousseauStoneVariant.Empirical
            || Owner.PlayerCombatState is not { } combat
            || combat.DrawPile.Cards.Count == 0
            || !_stoneState.TryClaimEmpiricalInspect())
        {
            return null;
        }

        if (skipSelection)
            return null;

        List<CardModel> topTwo = combat.DrawPile.Cards
            .Take(RousseauUncarvedStoneState.EmpiricalInspectCount)
            .ToList();
        CardModel? picked = preselectedToDiscard;
        if (picked is null)
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "ROUSSEAU_UNCARVED_STONE.empirical.selectionPrompt"), 0, 1);
            picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, topTwo, Owner, prefs)).FirstOrDefault();
        }
        if (picked is null || !topTwo.Contains(picked))
            return null;

        Flash();
        await CardPileCmd.Add(picked, PileType.Discard, CardPilePosition.Top, this);
        await PowerCmd.Apply<RegenPower>(
            choiceContext,
            Owner.Creature,
            RousseauUncarvedStoneState.EmpiricalRegenAmount,
            Owner.Creature,
            null);
        return picked;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return;

        RousseauStoneVariant variant = ResolveVariant();
        switch (variant)
        {
            case RousseauStoneVariant.Equality:
                if (Owner.PlayerCombatState is { } combat
                    && _stoneState.TryClaimEqualityTurnStart(
                        combat.DrawPile.Cards.Count,
                        combat.DiscardPile.Cards.Count))
                {
                    Flash();
                    await CardPileCmd.Draw(choiceContext, RousseauUncarvedStoneState.EqualityDrawCount, Owner);
                    await PowerCmd.Apply<PlatingPower>(
                        choiceContext,
                        Owner.Creature,
                        RousseauUncarvedStoneState.EqualityPlatingAmount,
                        Owner.Creature,
                        null);
                }
                break;

            case RousseauStoneVariant.Labor:
                if (_stoneState.TryClaimLaborNextTurnReward())
                {
                    Flash();
                    await PowerCmd.Apply<VigorPower>(
                        choiceContext,
                        Owner.Creature,
                        RousseauUncarvedStoneState.LaborVigorAmount,
                        Owner.Creature,
                        null);
                    await PowerCmd.Apply<StretchPower>(
                        choiceContext,
                        Owner.Creature,
                        RousseauUncarvedStoneState.LaborStretchAmount,
                        Owner.Creature,
                        null);
                }
                break;

            case RousseauStoneVariant.Preparedness:
                if (_stoneState.TryClaimPreparednessCombatStart())
                {
                    Flash();
                    await PowerCmd.Apply<BufferPower>(
                        choiceContext,
                        Owner.Creature,
                        RousseauUncarvedStoneState.PreparednessBufferAmount,
                        Owner.Creature,
                        null);
                    await CreatureCmd.GainBlock(
                        Owner.Creature,
                        RousseauUncarvedStoneState.PreparednessBlockAmount,
                        ValueProp.Unpowered,
                        cardPlay: null,
                        fast: true);
                }
                break;
        }
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        await base.BeforeFlush(choiceContext, player);
        if (ResolveVariant() == RousseauStoneVariant.Preparedness)
            await HandlePreparednessRetainAsync(choiceContext, player);
    }

    internal async Task<CardModel?> HandlePreparednessRetainAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedSkill = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() != RousseauStoneVariant.Preparedness
            || Owner.PlayerCombatState is not { } combat
            || !_stoneState.TryClaimPreparednessRetain())
        {
            return null;
        }

        if (skipSelection)
            return null;

        List<CardModel> skills = combat.Hand.Cards
            .Where(c => c.Type == CardType.Skill && !c.ShouldRetainThisTurn)
            .ToList();
        if (skills.Count == 0)
            return null;

        CardModel? picked = preselectedSkill;
        if (picked is null)
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "ROUSSEAU_UNCARVED_STONE.preparedness.selectionPrompt"), 0, 1);
            picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, skills, Owner, prefs)).FirstOrDefault();
        }
        if (picked is null || !skills.Contains(picked))
            return null;

        Flash();
        picked.GiveSingleTurnRetain();
        return picked;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (IsMutable && side == CombatSide.Player && Owner is not null
            && participants.Contains(Owner.Creature)
            && ResolveVariant() == RousseauStoneVariant.Labor
            && Owner.PlayerCombatState is { } combat)
        {
            if (_stoneState.ObserveLaborTurnEnd(combat.Energy))
                Flash();
        }
        return base.AfterSideTurnEnd(choiceContext, side, participants);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay play)
    {
        RousseauStoneVariant variant = ResolveVariant();
        if (variant != RousseauStoneVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(play.Player, Owner)) return;
            if (variant != RousseauStoneVariant.Iconoclast) return;

            _stoneCallbacks ??= new(ReferenceEqualityComparer.Instance);
            if (!_stoneCallbacks.Add(play)) return;

            if (!_stoneState.TryClaimIconoclastPlay(play.Resources.EnergySpent)) return;

            Flash();
            if (Owner.Creature.CombatState is { } cs)
            {
                foreach (Creature enemy in cs.HittableEnemies.Where(e => e.IsAlive).ToList())
                {
                    await PowerCmd.Apply<VulnerablePower>(
                        choiceContext,
                        enemy,
                        RousseauUncarvedStoneState.IconoclastVulnerableAmount,
                        Owner.Creature,
                        null);
                }
            }
            await PowerCmd.Apply<ThornsPower>(
                choiceContext,
                Owner.Creature,
                RousseauUncarvedStoneState.IconoclastThornsAmount,
                Owner.Creature,
                null);
            return;
        }

        await base.AfterCardPlayed(choiceContext, play);
        if (play.Player != Owner || play.IsAutoPlay || Owner.PlayerCombatState?.TurnNumber != 1
            || _invalidPreparationPayload is not null || !TryGetPreparation(out var preparation)
            || !TryCombatKey(out string key)) return;
        bool matches = preparation == MachiavelliPreparation.Bank
            ? play.Card.Type == CardType.Skill : play.Card.Type == CardType.Attack;
        if (Preparation.ObserveFirstManual(key, matches)) InvokeDisplayAmountChanged();
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStartLate(choiceContext, player);
        if (ResolveVariant() != RousseauStoneVariant.None) return;
        if (player != Owner || Owner.PlayerCombatState?.TurnNumber != 2 || _invalidPreparationPayload is not null
            || !TryGetPreparation(out var preparation) || !TryCombatKey(out string key)
            || !Preparation.TryClaim(key)) return;
        InvokeDisplayAmountChanged();
        Flash();
        if (preparation == MachiavelliPreparation.Bank)
            await CreatureCmd.GainBlock(Owner.Creature, 8, ValueProp.Unpowered, cardPlay: null, fast: true);
        else await PlayerCmd.GainEnergy(2m, Owner);
    }

    private bool TryGetPreparation(out MachiavelliPreparation preparation)
    {
        preparation = MachiavelliPreparation.None;
        if (ResolveVariant() != RousseauStoneVariant.None || !CanOfferMachiavelli) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.Players.Count != 1 || !ReferenceEquals(run.Players[0], Owner)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey
            || shared.MachiavelliFloodPreparation is not { Closed: true, EdgeCommitted: true } state
            || !MachiavelliFloodPreparationFlow.IsRouteConsistent(state, journey)) return false;
        preparation = state.Preparation; return true;
    }

    private static bool TryCombatKey(out string key)
    {
        key = string.Empty;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run?.CurrentRoom is not CombatRoom { Id: int id }) return false;
        key = $"{run.CurrentActIndex}:{run.ActFloor}:{id}"; return true;
    }
}
