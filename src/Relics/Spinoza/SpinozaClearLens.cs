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
/// 【清澈镜片】 (SpinozaClearLens):
/// At the start of each turn, upgrade all cards in your hand for this combat.
/// The first time each turn you play an upgraded card, gain 1 Energy, draw 2 cards, and gain 8 Block.
/// </summary>
public sealed class SpinozaClearLens : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private SpinozaClearLensState _state = new();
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

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner) return Task.CompletedTask;
        if (!_state.TryClaimTurnStart()) return Task.CompletedTask;

        var hand = Owner.PlayerCombatState?.Hand.Cards.ToArray();
        if (hand is not null && hand.Length > 0)
        {
            bool upgradedAny = false;
            foreach (CardModel card in hand)
            {
                if (card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                    upgradedAny = true;
                }
            }
            if (upgradedAny) Flash();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (!_state.TryClaimFirstUpgradedCardPlay(cardPlay.Card.IsUpgraded)) return;

        Flash();
        await PlayerCmd.GainEnergy(SpinozaClearLensState.EnergyReward, Owner);
        await CardPileCmd.Draw(choiceContext, SpinozaClearLensState.DrawReward, Owner);
        await CreatureCmd.GainBlock(
            Owner.Creature,
            SpinozaClearLensState.BlockReward,
            ValueProp.Unpowered,
            cardPlay: null,
            fast: true);
    }
}
