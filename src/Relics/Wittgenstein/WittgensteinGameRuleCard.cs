using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【游戏规则卡】 (WittgensteinGameRuleCard):
/// At combat start, choose Same Cost (同费) or Same Type (同类) as this combat's
/// rule. The first time each turn you play 2 consecutive cards matching the rule,
/// return the 2nd card from your discard pile to your hand with 0 cost this turn
/// and gain 4 Thorns.
/// </summary>
public sealed class WittgensteinGameRuleCard : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_freeCardsThisTurn is not null) _freeCardsThisTurn = new(_freeCardsThisTurn, _freeCardsThisTurn.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private WittgensteinGameRuleCardState _state = new();
    private HashSet<CardModel>? _freeCardsThisTurn;
    private HashSet<CardPlay>? _callbacks;
    private CardModel? _preparedReturnCard;

    internal WittgensteinRuleKind ActiveRule => _state.ActiveRule;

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
        _callbacks = null;
        _preparedReturnCard = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _freeCardsThisTurn = null;
        _callbacks = null;
        _preparedReturnCard = null;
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
            _callbacks = null;
            _preparedReturnCard = null;
        }
        return Task.CompletedTask;
    }

    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner
            || cardLocation.pileType != PileType.Discard)
        {
            return cardLocation;
        }

        if (_state.ActiveRule == WittgensteinRuleKind.None)
            _state.TryChooseRule(WittgensteinRuleKind.SameCost);

        if (!_state.WouldTrigger((int)card.Type, card.EnergyCost.CostsX, resources.EnergySpent))
            return cardLocation;

        _preparedReturnCard = card;
        return cardLocation with { pileType = PileType.Hand };
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        await HandleCombatStartRuleChoiceAsync(choiceContext, player);
    }

    internal async Task<WittgensteinRuleKind> HandleCombatStartRuleChoiceAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        WittgensteinRuleKind? preselectedRule = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || _state.ActiveRule != WittgensteinRuleKind.None)
        {
            return _state.ActiveRule;
        }

        WittgensteinRuleKind chosen;
        if (preselectedRule is { } preset && preset != WittgensteinRuleKind.None)
        {
            chosen = preset;
        }
        else if (skipSelection || Owner.Creature.CombatState is not CombatState cs)
        {
            chosen = WittgensteinRuleKind.SameCost;
        }
        else
        {
            CardModel sameCostOption = cs.CreateCard(ModelDb.Card<StrikeIronclad>(), Owner);
            CardModel sameTypeOption = cs.CreateCard(ModelDb.Card<DefendIronclad>(), Owner);
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "WITTGENSTEIN_GAME_RULE_CARD.selectionPrompt"), 1, 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
                choiceContext, [sameCostOption, sameTypeOption], Owner, prefs)).FirstOrDefault();
            chosen = ReferenceEquals(picked, sameTypeOption)
                ? WittgensteinRuleKind.SameType
                : WittgensteinRuleKind.SameCost;
        }

        if (_state.TryChooseRule(chosen))
            Flash();
        return _state.ActiveRule;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        if (_state.ActiveRule == WittgensteinRuleKind.None)
            _state.TryChooseRule(WittgensteinRuleKind.SameCost);

        if (!_state.ObserveCardPlayed(
            (int)cardPlay.Card.Type,
            cardPlay.Card.EnergyCost.CostsX,
            cardPlay.Resources.EnergySpent))
        {
            if (ReferenceEquals(_preparedReturnCard, cardPlay.Card))
                _preparedReturnCard = null;
            return;
        }

        Flash();
        bool redirectedToHand = ReferenceEquals(_preparedReturnCard, cardPlay.Card);
        _preparedReturnCard = null;
        if (redirectedToHand)
        {
            if (!cardPlay.Card.EnergyCost.CostsX)
            {
                _freeCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
                _freeCardsThisTurn.Add(cardPlay.Card);
            }
        }
        else if (Owner.PlayerCombatState is { } combat && combat.DiscardPile.Cards.Contains(cardPlay.Card))
        {
            await CardPileCmd.Add(cardPlay.Card, PileType.Hand, CardPilePosition.Bottom, this);
            if (!cardPlay.Card.EnergyCost.CostsX)
            {
                _freeCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
                _freeCardsThisTurn.Add(cardPlay.Card);
            }
        }
        await PowerCmd.Apply<ThornsPower>(
            choiceContext,
            Owner.Creature,
            WittgensteinGameRuleCardState.ThornsReward,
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
}
