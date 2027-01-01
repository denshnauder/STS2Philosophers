using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【唱片缺口】 (AdornoNotchedRecord):
/// 每回合你打出的每张与本回合已打出牌均不同名的牌，使你获得3点活力与3点拉伸；
/// 当你打出第4张不同名的牌时，从抽牌堆选择1张牌加入手中且本回合耗能变为0。
/// </summary>
public sealed class AdornoNotchedRecord : RelicModel
{
    private AdornoNotchedRecordState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override int DisplayAmount => _state.DistinctCount;
    public override bool ShowCounter => true;
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/rousseau_uncarved_stone_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/rousseau_uncarved_stone.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
        _callbacks = null;
        InvokeDisplayAmountChanged();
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
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        (bool isNew, bool reachedFourth) = _state.RecordCardName(cardPlay.Card.Id.Entry);
        if (!isNew)
            return;

        InvokeDisplayAmountChanged();
        Flash();
        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            Owner.Creature,
            AdornoNotchedRecordState.VigorAmount,
            Owner.Creature,
            null);
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            AdornoNotchedRecordState.StretchAmount,
            Owner.Creature,
            null);

        if (reachedFourth && Owner.PlayerCombatState is { } combat && combat.DrawPile.Cards.Count > 0)
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "ADORNO_NOTCHED_RECORD.selectionPrompt"), 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
                choiceContext, combat.DrawPile.Cards.ToList(), Owner, prefs)).FirstOrDefault();
            if (picked is not null)
            {
                await CardPileCmd.Add(picked, PileType.Hand);
                picked.EnergyCost.SetThisTurnOrUntilPlayed(0);
            }
        }
    }
}
