using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【试行章程】 (DeweyTrialCharter):
/// 每回合结束时，将你本回合打出的最后1张非消耗牌在本场战斗中升级并置于抽牌堆顶；
/// 下回合你首次打出该牌时，获得1点能量并抽1张牌。
/// </summary>
public sealed class DeweyTrialCharter : RelicModel
{
    private DeweyTrialCharterState _state = new();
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

        bool isExhaust = cardPlay.Card.Keywords.Contains(CardKeyword.Exhaust)
            || cardPlay.Card.Pile?.Type == PileType.Exhaust;
        if (!_state.ObserveCardPlayed(cardPlay.Card, isExhaust)) return;

        Flash();
        await PlayerCmd.GainEnergy(DeweyTrialCharterState.BonusEnergy, Owner);
        await CardPileCmd.Draw(choiceContext, DeweyTrialCharterState.BonusDraw, Owner);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimEndOfTurnCard(out CardModel? card) || card is null) return;
        if (card.Pile?.Type == PileType.Exhaust) return;

        Flash();
        if (card.IsUpgradable) CardCmd.Upgrade(card);
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top, this);
    }
}
