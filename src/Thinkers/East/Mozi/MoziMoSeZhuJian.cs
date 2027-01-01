using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class MoziMoSeZhuJian : RelicModel
{
    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    private MoziMoSeZhuJianState _moziMoSeZhuJian;
    private bool _hasResolvedPhilosophersGazeContinuation;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/mozi_mo_se_zhu_jian.png";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/mozi_mo_se_zhu_jian_outline.png";

    protected override string BigIconPath => "res://STS2Philosophers/images/mozi_mo_se_zhu_jian.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(MoziMoSeZhuJianState.BlockAmount, ValueProp.Unpowered),
    ];

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool HasResolvedPhilosophersGazeContinuation
    {
        get => _hasResolvedPhilosophersGazeContinuation;
        private set
        {
            AssertMutable();
            _hasResolvedPhilosophersGazeContinuation = value;
        }
    }

    internal void RecordPhilosophersGazeContinuation()
    {
        HasResolvedPhilosophersGazeContinuation = true;
    }

    internal void RestorePhilosophersGazeContinuation(bool resolved)
    {
        HasResolvedPhilosophersGazeContinuation = resolved;
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool CurrentRoundUnharmed
    {
        get => _moziMoSeZhuJian.CurrentTurnUnharmed;
        set
        {
            AssertMutable();
            _moziMoSeZhuJian.CurrentTurnUnharmed = value;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastBoundaryTurn
    {
        get => _moziMoSeZhuJian.LastBoundaryTurn;
        set
        {
            AssertMutable();
            _moziMoSeZhuJian.LastBoundaryTurn = Math.Max(0, value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastRewardedTurn
    {
        get => _moziMoSeZhuJian.LastRewardedTurn;
        set
        {
            AssertMutable();
            _moziMoSeZhuJian.LastRewardedTurn = Math.Max(0, value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastBlockGrantedTurn
    {
        get => _moziMoSeZhuJian.LastBlockGrantedTurn;
        set
        {
            AssertMutable();
            _moziMoSeZhuJian.LastBlockGrantedTurn = Math.Max(0, value);
        }
    }

    public override Task BeforeCombatStart()
    {
        ResetCombatState();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner.Creature))
        {
            return Task.CompletedTask;
        }

        PlayerCombatState? playerCombatState = Owner.PlayerCombatState;
        if (playerCombatState is null)
        {
            return Task.CompletedTask;
        }

        MoziMoSeZhuJianState nextState = _moziMoSeZhuJian;
        if (nextState.BeginPlayerTurn(playerCombatState.TurnNumber))
        {
            ApplyState(nextState);
            UpdatePresentation();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterBlockCleared(Creature creature)
    {
        if (creature != Owner.Creature)
        {
            return;
        }

        PlayerCombatState? playerCombatState = Owner.PlayerCombatState;
        if (playerCombatState is null)
        {
            return;
        }

        int turnNumber = playerCombatState.TurnNumber;
        MoziMoSeZhuJianState nextState = _moziMoSeZhuJian;
        if (!nextState.TryMarkBlockGranted(turnNumber))
        {
            return;
        }

        ApplyState(nextState);
        ICombatState? combatState = Owner.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        List<Creature> targets = combatState.Creatures
            .Where(target => target.IsAlive)
            .ToList();
        Flash();
        foreach (Creature target in targets)
        {
            await CreatureCmd.GainBlock(
                target,
                DynamicVars.Block,
                cardPlay: null,
                fast: true);
        }
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        ICombatState? combatState = Owner.Creature.CombatState;
        if (delta >= 0m
            || !CombatManager.Instance.IsInProgress
            || combatState is null
            || !combatState.ContainsCreature(creature))
        {
            return Task.CompletedTask;
        }

        MoziMoSeZhuJianState nextState = _moziMoSeZhuJian;
        if (nextState.RecordHpChange(delta))
        {
            ApplyState(nextState);
            UpdatePresentation();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner.Creature))
        {
            return;
        }

        PlayerCombatState? playerCombatState = Owner.PlayerCombatState;
        if (playerCombatState is null)
        {
            return;
        }

        MoziMoSeZhuJianState nextState = _moziMoSeZhuJian;
        if (!nextState.TryClaimTurnEndReward(playerCombatState.TurnNumber))
        {
            return;
        }

        ApplyState(nextState);
        UpdatePresentation();
        Flash();
        await PowerCmd.Apply<StrengthPower>(
            choiceContext,
            Owner.Creature,
            MoziMoSeZhuJianState.StrengthReward,
            Owner.Creature,
            null);
        await PowerCmd.Apply<DexterityPower>(
            choiceContext,
            Owner.Creature,
            MoziMoSeZhuJianState.DexterityReward,
            Owner.Creature,
            null);
        await CreatureCmd.Heal(Owner.Creature, MoziMoSeZhuJianState.HealReward);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        ResetCombatState();
        return Task.CompletedTask;
    }

    private void ResetCombatState()
    {
        MoziMoSeZhuJianState nextState = _moziMoSeZhuJian;
        nextState.Reset();
        ApplyState(nextState);
        UpdatePresentation();
    }

    private void ApplyState(MoziMoSeZhuJianState state)
    {
        AssertMutable();
        _moziMoSeZhuJian = state;
    }

    private void UpdatePresentation()
    {
        Status = _moziMoSeZhuJian.CurrentTurnUnharmed
            ? RelicStatus.Active
            : RelicStatus.Normal;
    }
}
