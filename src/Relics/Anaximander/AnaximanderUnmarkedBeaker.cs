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

namespace STS2Philosophers;

/// <summary>
/// 【无刻度量杯】 (AnaximanderUnmarkedBeaker):
/// At the start of each turn, if you have an equal number of Attacks and Skills in hand
/// (at least 1 of each), upgrade all cards in your hand for this combat and gain 6 Plating.
/// </summary>
public sealed class AnaximanderUnmarkedBeaker : RelicModel
{
    private AnaximanderUnmarkedBeakerState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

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
            _state.BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnStart()) return;

        CardModel[]? hand = Owner.PlayerCombatState?.Hand.Cards.ToArray();
        if (hand is null || hand.Length == 0) return;

        int attacks = hand.Count(c => c.Type == CardType.Attack);
        int skills = hand.Count(c => c.Type == CardType.Skill);
        if (attacks < 1 || attacks != skills) return;

        Flash();
        foreach (CardModel card in hand)
        {
            if (card.IsUpgradable)
                CardCmd.Upgrade(card);
        }

        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            AnaximanderUnmarkedBeakerState.PlatingReward,
            Owner.Creature,
            null);
    }
}
