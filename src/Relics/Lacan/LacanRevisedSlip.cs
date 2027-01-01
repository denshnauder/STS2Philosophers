using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【改口的签条】 (LacanRevisedSlip):
/// First single-target Attack each turn applies 4 Neurosurge (精神过载) to target and sets
/// 1 random other card in hand to 0 cost this turn; if >=2 enemies are present, also applies
/// 4 Neurosurge to another random enemy.
/// </summary>
public sealed class LacanRevisedSlip : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private LacanRevisedSlipState _state = new();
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

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner
            || cardPlay.Card.Type != CardType.Attack
            || cardPlay.Card.TargetType != TargetType.AnyEnemy
            || cardPlay.Target is not { IsEnemy: true } target
            || Owner.PlayerCombatState is not { } combat
            || Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        if (!_state.TryClaimFirstSingleTargetAttack())
            return;

        Flash();
        if (target.IsAlive)
        {
            await PowerCmd.Apply<NeurosurgePower>(
                choiceContext,
                target,
                LacanRevisedSlipState.NeurosurgeAmount,
                Owner.Creature,
                null);
        }

        List<CardModel> otherHandCards = combat.Hand.Cards
            .Where(c => !ReferenceEquals(c, cardPlay.Card) && !c.EnergyCost.CostsX)
            .ToList();
        if (otherHandCards.Count > 0)
        {
            int idx = Owner.RunState?.Rng?.CombatCardSelection is { } rng
                ? rng.NextInt(otherHandCards.Count)
                : 0;
            _freeCardThisTurn = otherHandCards[Math.Clamp(idx, 0, otherHandCards.Count - 1)];
        }

        List<Creature> otherEnemies = combatState.HittableEnemies
            .Where(e => !ReferenceEquals(e, target) && e.IsAlive)
            .ToList();
        if (combatState.HittableEnemies.Count >= 2 && otherEnemies.Count > 0)
        {
            int enemyIdx = Owner.RunState?.Rng?.CombatTargets is { } targetRng
                ? targetRng.NextInt(otherEnemies.Count)
                : 0;
            Creature secondTarget = otherEnemies[Math.Clamp(enemyIdx, 0, otherEnemies.Count - 1)];
            await PowerCmd.Apply<NeurosurgePower>(
                choiceContext,
                secondTarget,
                LacanRevisedSlipState.NeurosurgeAmount,
                Owner.Creature,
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
