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
/// 【悬衡】 (SextusSuspendedScale):
/// 每回合你首次打出攻击牌后，获得等同于其基础耗能×4的拉伸；
/// 每回合你首次打出技能牌后，获得等同于其基础耗能×4的活力。
/// </summary>
public sealed class SextusSuspendedScale : RelicModel
{
    private SextusSuspendedScaleState _state = new();
    private HashSet<CardPlay>? _callbacks;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_question_cup_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_question_cup.svg";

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

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        int baseCost = cardPlay.Card.EnergyCost.CostsX
            ? 0
            : Math.Max(0, cardPlay.Card.EnergyCost.Canonical);
        decimal bonus = SextusSuspendedScaleState.ComputeBonus(baseCost);

        if (cardPlay.Card.Type == CardType.Attack && _state.TryClaimFirstAttack())
        {
            if (bonus <= 0m) return;
            Flash();
            await PowerCmd.Apply<StretchPower>(choiceContext, Owner.Creature, bonus, Owner.Creature, null);
        }
        else if (cardPlay.Card.Type == CardType.Skill && _state.TryClaimFirstSkill())
        {
            if (bonus <= 0m) return;
            Flash();
            await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, bonus, Owner.Creature, null);
        }
    }
}
