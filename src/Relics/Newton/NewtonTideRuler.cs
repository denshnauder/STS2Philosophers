using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【潮汐尺】 (NewtonTideRuler):
/// At the start of odd turns, gain 6 Vigor and draw 1 card.
/// At the start of even turns, gain 6 Plating and 6 Stretch.
/// </summary>
public sealed class NewtonTideRuler : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private NewtonTideRulerState _state = new();

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (!_state.TryClaimTurn(turn)) return;

        Flash();
        if (turn % 2 == 1)
        {
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, NewtonTideRulerState.OddVigor, Owner.Creature, null);
            await CardPileCmd.Draw(choiceContext, NewtonTideRulerState.OddDraw, Owner);
        }
        else
        {
            await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, NewtonTideRulerState.EvenPlating, Owner.Creature, null);
            await PowerCmd.Apply<StretchPower>(choiceContext, Owner.Creature, NewtonTideRulerState.EvenStretch, Owner.Creature, null);
        }
    }
}
