using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【发芽的石模】 (SchellingSproutingMold):
/// At the end of each turn, if you have an unplayed upgradable card in hand,
/// randomly upgrade 1 of them for this combat, Retain it for the next turn, and gain 2 Regen.
/// </summary>
public sealed class SchellingSproutingMold : RelicModel
{
    private SchellingSproutingMoldState _state = new();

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

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnEnd()) return;

        CardModel[]? upgradable = Owner.PlayerCombatState?.Hand.Cards
            .Where(c => c.IsUpgradable)
            .ToArray();
        if (upgradable is null || upgradable.Length == 0) return;

        CardModel chosen = Owner.RunState.Rng.CombatCardSelection.NextItem(upgradable) ?? upgradable[0];
        Flash();
        CardCmd.Upgrade(chosen);
        chosen.GiveSingleTurnRetain();
        await PowerCmd.Apply<RegenPower>(
            choiceContext,
            Owner.Creature,
            SchellingSproutingMoldState.RegenReward,
            Owner.Creature,
            null);
    }
}
