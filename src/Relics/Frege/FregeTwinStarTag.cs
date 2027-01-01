using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【双名星签】 (FregeTwinStarTag):
/// The first time each turn you play a 2nd differently-named Attack targeting
/// the same enemy, that Attack deals +50% damage and adds a 0-cost temporary
/// Exhaust copy of 1 random Skill to your hand.
/// </summary>
public sealed class FregeTwinStarTag : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_freeTempCopies is not null) _freeTempCopies = new(_freeTempCopies, _freeTempCopies.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private FregeTwinStarTagState _state = new();
    private CardModel? _activeBoostCard;
    private HashSet<CardModel>? _freeTempCopies;
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _activeBoostCard = null;
        _freeTempCopies = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _activeBoostCard = null;
        _freeTempCopies = null;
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
            _activeBoostCard = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(cardPlay.Player, Owner)
            && cardPlay.Card.Type == CardType.Attack && cardPlay.Target is { } target
            && _state.WouldTriggerSecondDifferentAttack(target, cardPlay.Card.Id.Entry))
        {
            _activeBoostCard = cardPlay.Card;
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal damage,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(dealer, Owner.Creature)
            || cardSource is not { Type: CardType.Attack } || cardSource.Owner != Owner)
        {
            return 1m;
        }

        if (_activeBoostCard is not null && ReferenceEquals(cardSource, _activeBoostCard))
            return FregeTwinStarTagState.SecondAttackMultiplier;

        if (target is not null && _state.WouldTriggerSecondDifferentAttack(target, cardSource.Id.Entry))
            return FregeTwinStarTagState.SecondAttackMultiplier;

        return 1m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        if (ReferenceEquals(cardPlay.Card, _activeBoostCard))
            _activeBoostCard = null;

        if (cardPlay.Card.Type != CardType.Attack || cardPlay.Target is not { } target)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        if (!_state.ObserveAttackPlayed(target, cardPlay.Card.Id.Entry))
            return;

        Flash();
        await AddRandomTempSkillToHandAsync();
    }

    private async Task AddRandomTempSkillToHandAsync()
    {
        if (Owner?.Creature.CombatState is not CombatState combatState)
            return;

        List<CardModel> candidates = [];
        try
        {
            IEnumerable<CardModel>? poolCards = Owner.Character?.CardPool?.AllCards;
            if (poolCards is not null)
            {
                candidates = poolCards
                    .Where(c => c.Type == CardType.Skill
                        && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                    .ToList();
            }
        }
        catch
        {
            candidates = [];
        }
        CardModel canonical;
        if (candidates.Count > 0)
        {
            int index = Owner.RunState?.Rng?.CombatCardGeneration is { } rng
                ? rng.NextInt(candidates.Count)
                : 0;
            canonical = candidates[Math.Clamp(index, 0, candidates.Count - 1)];
        }
        else
        {
            canonical = ModelDb.Card<DefendIronclad>();
        }

        CardModel copy = combatState.CreateCard(canonical, Owner);
        CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
        if (!copy.EnergyCost.CostsX)
        {
            _freeTempCopies ??= new(ReferenceEqualityComparer.Instance);
            _freeTempCopies.Add(copy);
        }
        await CardPileCmd.Add(copy, PileType.Hand, CardPilePosition.Bottom, this);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeTempCopies is null || !_freeTempCopies.Contains(card))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
