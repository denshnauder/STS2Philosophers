using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【磨镜架】 (SpinozaGrindingFrame):
/// Whenever an enemy would apply Vulnerable, Weak, or Frail to you, transfer that debuff
/// to another random alive enemy (or negate it if no other alive enemy exists; up to 3 times
/// per combat), and gain 5 Stretch.
/// </summary>
public sealed class SpinozaGrindingFrame : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private readonly record struct PendingTransfer(PowerModel CanonicalPower, decimal Amount, Creature? Applier);

    private SpinozaGrindingFrameState _state = new();
    private PendingTransfer? _pendingTransfer;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    public override bool ShowCounter => CombatManager.Instance.IsInProgress;

    public override int DisplayAmount => _state.TriggersRemaining;

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _pendingTransfer = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _pendingTransfer = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower,
        Creature target,
        decimal amount,
        Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (!IsMutable || Owner is null || !ReferenceEquals(target, Owner.Creature) || amount <= 0m)
            return false;
        if (applier is not { IsEnemy: true })
            return false;
        if (canonicalPower is not (VulnerablePower or WeakPower or FrailPower))
            return false;
        if (!_state.TryConsumeTrigger())
            return false;

        modifiedAmount = 0m;
        _pendingTransfer = new PendingTransfer(canonicalPower, amount, applier);
        InvokeDisplayAmountChanged();
        return true;
    }

    public override async Task AfterModifyingPowerAmountReceived(PowerModel canonicalPower)
    {
        if (!IsMutable || Owner is null || _pendingTransfer is not { } pending)
            return;
        _pendingTransfer = null;

        Flash();
        PlayerChoiceContext choiceContext = new BlockingPlayerChoiceContext();
        Creature[] otherEnemies = Owner.Creature.CombatState?.Enemies
            .Where(e => e.IsAlive && !ReferenceEquals(e, pending.Applier))
            .ToArray() ?? Array.Empty<Creature>();
        if (otherEnemies.Length > 0)
        {
            Creature recipient = Owner.RunState.Rng.CombatTargets.NextItem(otherEnemies) ?? otherEnemies[0];
            if (pending.CanonicalPower is VulnerablePower)
                await PowerCmd.Apply<VulnerablePower>(choiceContext, recipient, pending.Amount, Owner.Creature, null);
            else if (pending.CanonicalPower is WeakPower)
                await PowerCmd.Apply<WeakPower>(choiceContext, recipient, pending.Amount, Owner.Creature, null);
            else if (pending.CanonicalPower is FrailPower)
                await PowerCmd.Apply<FrailPower>(choiceContext, recipient, pending.Amount, Owner.Creature, null);
        }

        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            SpinozaGrindingFrameState.StretchReward,
            Owner.Creature,
            null);
    }
}
