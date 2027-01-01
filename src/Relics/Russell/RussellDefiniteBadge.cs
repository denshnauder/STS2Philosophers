using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【唯一指称牌】 (RussellDefiniteBadge):
/// - DefiniteDescription (唯一指称): After the first card you play each turn, if
///   your hand contains exactly 1 card of some type (Attack, Skill, or Power),
///   Upgrade that card for this combat, set its cost to 0 this turn, and gain 8 Stretch.
/// - LogicalAtomism (逻辑原子): At combat start and whenever you shuffle, add up
///   to 2 singleton cards (cards appearing only once in your piles) from your draw
///   pile to your hand, and increase their damage and Block by +6 this turn.
/// </summary>
public sealed class RussellDefiniteBadge : RelicModel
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

    private const string TitleSuffixVarName = "BadgeTitleSuffix";
    private const string EffectBodyVarName = "BadgeEffectBody";

    private RussellDefiniteBadgeState _state = new();
    private string _variantPayload = RussellDefiniteBadgeState.EncodeVariant(RussellDefiniteBadgeVariant.DefiniteDescription);
    private HashSet<CardModel>? _freeCardsThisTurn;
    private HashSet<CardModel>? _atomismBoostedThisTurn;
    private HashSet<CardPlay>? _callbacks;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string VariantPayload
    {
        get => _variantPayload;
        private set
        {
            AssertMutable();
            _variantPayload = RussellDefiniteBadgeState.EncodeVariant(
                RussellDefiniteBadgeState.ParseVariant(value));
            SyncDynamicVars();
        }
    }

    internal RussellDefiniteBadgeVariant ResolveVariant() =>
        RussellDefiniteBadgeState.ParseVariant(_variantPayload);

    internal void ConfigureVariant(RussellDefiniteBadgeVariant variant)
    {
        AssertMutable();
        _variantPayload = RussellDefiniteBadgeState.EncodeVariant(variant);
        SyncDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        RussellDefiniteBadgeVariant variant = ResolveVariant();
        string suffixKey = variant == RussellDefiniteBadgeVariant.LogicalAtomism
            ? "RUSSELL_DEFINITE_BADGE.atomism.suffix"
            : "RUSSELL_DEFINITE_BADGE.definite.suffix";
        string bodyKey = variant == RussellDefiniteBadgeVariant.LogicalAtomism
            ? "RUSSELL_DEFINITE_BADGE.atomism.body"
            : "RUSSELL_DEFINITE_BADGE.definite.body";
        try
        {
            if (DynamicVars.TryGetValue(TitleSuffixVarName, out DynamicVar? suffix) && suffix is StringVar sv)
                sv.StringValue = new LocString("relics", suffixKey).GetRawText();
            if (DynamicVars.TryGetValue(EffectBodyVarName, out DynamicVar? body) && body is StringVar bv)
                bv.StringValue = new LocString("relics", bodyKey).GetRawText();
        }
        catch
        {
            // Headless runtime checks without a loaded LocManager skip UI text sync.
        }
    }

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_freeCardsThisTurn is not null) _freeCardsThisTurn = new(_freeCardsThisTurn, _freeCardsThisTurn.Comparer);
        if (_atomismBoostedThisTurn is not null) _atomismBoostedThisTurn = new(_atomismBoostedThisTurn, _atomismBoostedThisTurn.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
        SyncDynamicVars();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _freeCardsThisTurn = null;
        _atomismBoostedThisTurn = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _freeCardsThisTurn = null;
        _atomismBoostedThisTurn = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _state.BeginTurn();
            _freeCardsThisTurn = null;
            _atomismBoostedThisTurn = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return;

        if (ResolveVariant() == RussellDefiniteBadgeVariant.LogicalAtomism
            && _state.TryClaimAtomismCombatStart())
        {
            await PullSingletonCardsAsync();
        }
    }

    public override async Task AfterShuffle(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return;

        if (ResolveVariant() == RussellDefiniteBadgeVariant.LogicalAtomism)
            await PullSingletonCardsAsync();
    }

    internal async Task<int> PullSingletonCardsAsync()
    {
        if (!IsMutable || Owner?.PlayerCombatState is not { } combat)
            return 0;

        Dictionary<ModelId, int> counts = [];
        foreach (CardModel c in combat.Hand.Cards)
            counts[c.Id] = counts.GetValueOrDefault(c.Id) + 1;
        foreach (CardModel c in combat.DrawPile.Cards)
            counts[c.Id] = counts.GetValueOrDefault(c.Id) + 1;
        foreach (CardModel c in combat.DiscardPile.Cards)
            counts[c.Id] = counts.GetValueOrDefault(c.Id) + 1;

        List<CardModel> singletons = combat.DrawPile.Cards
            .Where(c => counts.GetValueOrDefault(c.Id) == 1)
            .Take(RussellDefiniteBadgeState.AtomismPullMax)
            .ToList();

        if (singletons.Count == 0)
            return 0;

        Flash();
        _atomismBoostedThisTurn ??= new(ReferenceEqualityComparer.Instance);
        foreach (CardModel card in singletons)
        {
            await CardPileCmd.Add(card, PileType.Hand, CardPilePosition.Bottom, this);
            _atomismBoostedThisTurn.Add(card);
        }
        return singletons.Count;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;
        if (ResolveVariant() != RussellDefiniteBadgeVariant.DefiniteDescription)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        if (!_state.TryClaimDefiniteFirstPlay())
            return;

        if (Owner.PlayerCombatState is not { } combat)
            return;

        int attackCount = 0;
        int skillCount = 0;
        int powerCount = 0;
        foreach (CardModel c in combat.Hand.Cards)
        {
            if (c.Type == CardType.Attack) attackCount++;
            else if (c.Type == CardType.Skill) skillCount++;
            else if (c.Type == CardType.Power) powerCount++;
        }

        CardModel? uniqueCard = combat.Hand.Cards.FirstOrDefault(c =>
            (c.Type == CardType.Attack && attackCount == 1)
            || (c.Type == CardType.Skill && skillCount == 1)
            || (c.Type == CardType.Power && powerCount == 1));

        if (uniqueCard is null)
            return;

        Flash();
        if (uniqueCard.IsUpgradable)
            CardCmd.Upgrade(uniqueCard);
        if (!uniqueCard.EnergyCost.CostsX)
        {
            _freeCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
            _freeCardsThisTurn.Add(uniqueCard);
        }
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            RussellDefiniteBadgeState.DefiniteStretchAmount,
            Owner.Creature,
            null);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCardsThisTurn is null || !_freeCardsThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(dealer, Owner.Creature)
            || cardSource is null || _atomismBoostedThisTurn is null
            || !_atomismBoostedThisTurn.Contains(cardSource))
        {
            return 0m;
        }
        return RussellDefiniteBadgeState.AtomismBonusAmount;
    }

    public override decimal ModifyBlockAdditive(
        Creature target,
        decimal block,
        ValueProp props,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(target, Owner.Creature)
            || cardSource is null || _atomismBoostedThisTurn is null
            || !_atomismBoostedThisTurn.Contains(cardSource))
        {
            return 0m;
        }
        return RussellDefiniteBadgeState.AtomismBonusAmount;
    }
}
