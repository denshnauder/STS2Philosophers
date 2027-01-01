using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【空白席位】 (ArendtBlankSeat):
/// Each turn, when you play your 3rd differently-named card, gain 1 Energy, draw 2 cards, and gain 10 Block.
/// Each turn, when you play your 5th differently-named card, upgrade all cards in your hand for this combat.
/// </summary>
public sealed class ArendtBlankSeat : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private ArendtBlankSeatState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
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
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        _state.ObservePlayedCard(cardPlay.Card.Id.Entry, out bool triggerThird, out bool triggerFifth);

        if (triggerThird)
        {
            Flash();
            await PlayerCmd.GainEnergy(ArendtBlankSeatState.ThirdDistinctEnergy, Owner);
            await CardPileCmd.Draw(choiceContext, ArendtBlankSeatState.ThirdDistinctDraw, Owner);
            await CreatureCmd.GainBlock(
                Owner.Creature,
                ArendtBlankSeatState.ThirdDistinctBlock,
                ValueProp.Unpowered,
                cardPlay: null,
                fast: true);
        }

        if (triggerFifth)
        {
            Flash();
            var hand = Owner.PlayerCombatState?.Hand.Cards.ToArray();
            if (hand is not null)
            {
                foreach (CardModel card in hand)
                {
                    if (card.IsUpgradable)
                        CardCmd.Upgrade(card);
                }
            }
        }
    }
}
