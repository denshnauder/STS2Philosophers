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
/// 【扣押令残页】 (CamusDetentionFragment):
/// 每回合你首次对生命值最高的敌人打出单体攻击牌时，该牌伤害提高50%并使你获得6点荆棘；
/// 当你生命值低于50%时，每回合开始获得1点能量与4层覆甲。
/// </summary>
public sealed class CamusDetentionFragment : RelicModel
{
    private CamusDetentionFragmentState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private CardPlay? _qualifiedAttack;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_balance_weight_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _qualifiedAttack = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _qualifiedAttack = null;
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
            _qualifiedAttack = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnStart()) return;
        if (!CamusDetentionFragmentState.IsBelowHalfHp(Owner.Creature.CurrentHp, Owner.Creature.MaxHp))
            return;

        Flash();
        await PlayerCmd.GainEnergy(CamusDetentionFragmentState.LowHpTurnEnergy, Owner);
        await PowerCmd.Apply<PlatingPower>(
            choiceContext, Owner.Creature, CamusDetentionFragmentState.LowHpTurnPlating, Owner.Creature, null);
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        // The target can lose its lead during the attack. Qualify once at play time.
        if (IsMutable && Owner is not null && ReferenceEquals(play.Player, Owner)
            && !_state.FirstHighestHpAttackClaimedThisTurn && _qualifiedAttack is null
            && play.Card is { Type: CardType.Attack, TargetType: TargetType.AnyEnemy }
            && play.Target is { IsEnemy: true, IsAlive: true } target && IsHighestCurrentHpEnemy(target))
            _qualifiedAttack = play;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(dealer, Owner.Creature)
            || _state.FirstHighestHpAttackClaimedThisTurn
            || cardSource is not { Type: CardType.Attack, TargetType: TargetType.AnyEnemy }
            || target is not { IsEnemy: true, IsAlive: true }
            || (_qualifiedAttack is null
                ? !IsHighestCurrentHpEnemy(target)
                : !ReferenceEquals(_qualifiedAttack.Card, cardSource)
                  || !ReferenceEquals(_qualifiedAttack.Target, target)
                  || (cardPlay is not null && !ReferenceEquals(cardPlay, _qualifiedAttack))))
        {
            return 1m;
        }

        return CamusDetentionFragmentState.DamageMultiplier;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (!ReferenceEquals(_qualifiedAttack, cardPlay)) return;
        _qualifiedAttack = null;
        if (!_state.TryClaimFirstHighestHpAttack()) return;

        Flash();
        await PowerCmd.Apply<ThornsPower>(
            choiceContext, Owner.Creature, CamusDetentionFragmentState.AttackThorns, Owner.Creature, null);
    }

    private bool IsHighestCurrentHpEnemy(Creature candidate)
    {
        if (Owner?.Creature.CombatState is not { } combat) return false;
        int maxHp = -1;
        foreach (Creature enemy in combat.Enemies)
        {
            if (enemy.IsAlive && enemy.CurrentHp > maxHp)
                maxHp = enemy.CurrentHp;
        }
        return maxHp >= 0 && candidate.CurrentHp >= maxHp;
    }
}
