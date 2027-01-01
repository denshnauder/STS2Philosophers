using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【缺齿的锤子】 (HeideggerNotchedHammer):
/// First Skill each turn sets the highest-cost card in your hand to 0 cost this turn;
/// whenever you draw an Unplayable card, immediately Exhaust it, gain 12 Block,
/// and deal 12 damage to ALL enemies.
/// </summary>
public sealed class HeideggerNotchedHammer : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private HeideggerNotchedHammerState _state = new();
    private CardModel? _freeCardThisTurn;

    internal CardModel? FreeCardThisTurn => _freeCardThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _freeCardThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _freeCardThisTurn = null;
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
            _freeCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _freeCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner
            || cardPlay.Card.Type != CardType.Skill
            || Owner.PlayerCombatState is not { } combat)
        {
            return Task.CompletedTask;
        }

        if (!_state.TryClaimFirstSkill())
            return Task.CompletedTask;

        CardModel? highest = combat.Hand.Cards
            .Where(c => !ReferenceEquals(c, cardPlay.Card) && !c.EnergyCost.CostsX)
            .OrderByDescending(c => c.EnergyCost.GetWithModifiers(CostModifiers.All))
            .FirstOrDefault();

        if (highest is not null)
        {
            Flash();
            _freeCardThisTurn = highest;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner
            || !card.Keywords.Contains(CardKeyword.Unplayable)
            || Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        Flash();
        await CardCmd.Exhaust(choiceContext, card);
        await CreatureCmd.GainBlock(
            Owner.Creature,
            HeideggerNotchedHammerState.UnplayableDrawBlock,
            ValueProp.Unpowered,
            null);

        foreach (Creature target in combatState.HittableEnemies.ToArray())
        {
            await CreatureCmd.Damage(
                choiceContext,
                target,
                HeideggerNotchedHammerState.UnplayableDrawDamage,
                ValueProp.Unpowered,
                null,
                null);
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCardThisTurn is null || !ReferenceEquals(card, _freeCardThisTurn))
        {
            return false;
        }

        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
