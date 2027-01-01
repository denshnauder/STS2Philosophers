using MegaCrit.Sts2.Core.Commands;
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
/// 【定形杯】 (ParmenidesFixedCup):
/// At the start of each combat, gain 2 Artifact and 1 Buffer.
/// At the end of each turn, retain up to 15 Block for next turn.
/// </summary>
public sealed class ParmenidesFixedCup : RelicModel
{
    private ParmenidesFixedCupState _state = new();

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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimCombatStart()) return;

        Flash();
        await PowerCmd.Apply<ArtifactPower>(
            choiceContext,
            Owner.Creature,
            ParmenidesFixedCupState.CombatStartArtifact,
            Owner.Creature,
            null);
        await PowerCmd.Apply<BufferPower>(
            choiceContext,
            Owner.Creature,
            ParmenidesFixedCupState.CombatStartBuffer,
            Owner.Creature,
            null);
    }

    public override bool ShouldClearBlock(Creature creature)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(creature, Owner.Creature))
            _state.CaptureBlockBeforeClear(creature.Block);
        return true;
    }

    public override async Task AfterBlockCleared(Creature creature)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(creature, Owner.Creature)) return;
        if (!_state.TryConsumeRetainedBlock(out int retained)) return;

        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, retained, ValueProp.Unpowered, null, fast: true);
    }
}
