using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【三栏观察册】 (ComteThreeColumnJournal):
/// 战斗中每当你集齐打出过攻击牌、技能牌与能力牌各1张（可重复集齐并重置）时，
/// 获得1点能量、抽2张牌、获得3层再生，并将弃牌堆中1张自选牌置于抽牌堆顶。
/// </summary>
public sealed class ComteThreeColumnJournal : RelicModel
{
    private ComteThreeColumnJournalState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override int DisplayAmount => _state.CompletedColumns;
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

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        CardType type = cardPlay.Card.Type;
        bool completed = _state.ObserveCardType(
            type == CardType.Attack,
            type == CardType.Skill,
            type == CardType.Power);
        InvokeDisplayAmountChanged();
        if (!completed)
            return;

        Flash();
        await PlayerCmd.GainEnergy(ComteThreeColumnJournalState.EnergyAmount, Owner);
        await CardPileCmd.Draw(choiceContext, ComteThreeColumnJournalState.DrawAmount, Owner);
        await PowerCmd.Apply<RegenPower>(
            choiceContext,
            Owner.Creature,
            ComteThreeColumnJournalState.RegenAmount,
            Owner.Creature,
            null);

        if (Owner.PlayerCombatState is { } combat && combat.DiscardPile.Cards.Count > 0)
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "COMTE_THREE_COLUMN_JOURNAL.discardToTopPrompt"), 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
                choiceContext, combat.DiscardPile.Cards.ToList(), Owner, prefs)).FirstOrDefault();
            if (picked is not null)
            {
                await CardPileCmd.Add(picked, PileType.Draw, CardPilePosition.Top);
            }
        }
    }
}
