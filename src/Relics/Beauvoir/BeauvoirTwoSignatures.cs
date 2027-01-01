using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【两份署名】 (BeauvoirTwoSignatures):
/// First 0-cost card each turn grants 8 Vigor and draws 1 card;
/// first >=2-cost card each turn grants 10 Block and retains your Block at the start of next turn.
/// </summary>
public sealed class BeauvoirTwoSignatures : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private BeauvoirTwoSignaturesState _state = new();

    internal bool RetainBlockNextTurn => _state.RetainBlockNextTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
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
        }
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(player, Owner))
        {
            _state.ClearRetainBlockAfterTurnStart();
        }
        return Task.CompletedTask;
    }

    public override bool ShouldClearBlock(Creature creature)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(creature, Owner.Creature)
            && _state.RetainBlockNextTurn)
        {
            return false;
        }
        return true;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner)
            return;

        int effectiveCost = Math.Max(cardPlay.Resources.EnergySpent, cardPlay.Resources.EnergyValue);

        if (effectiveCost == 0 && _state.TryClaimZeroCost())
        {
            Flash();
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                BeauvoirTwoSignaturesState.ZeroCostVigor,
                Owner.Creature,
                null);
            await CardPileCmd.Draw(choiceContext, BeauvoirTwoSignaturesState.ZeroCostDraw, Owner);
        }
        else if (effectiveCost >= BeauvoirTwoSignaturesState.HighCostThreshold && _state.TryClaimHighCost())
        {
            Flash();
            await CreatureCmd.GainBlock(
                Owner.Creature,
                BeauvoirTwoSignaturesState.HighCostBlock,
                ValueProp.Unpowered,
                null);
        }
    }
}
