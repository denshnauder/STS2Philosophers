using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【空白证页】 (AnselmBlankProofPage):
/// 每场战斗开始时获得1点能量、1层缓冲，并从3张随机稀有牌中选择1张以0费加入手中。
/// </summary>
public sealed class AnselmBlankProofPage : RelicModel
{
    private AnselmBlankProofPageState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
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
        await PlayerCmd.GainEnergy(AnselmBlankProofPageState.OpeningEnergy, Owner);
        await PowerCmd.Apply<BufferPower>(
            choiceContext,
            Owner.Creature,
            AnselmBlankProofPageState.OpeningBuffer,
            Owner.Creature,
            null);

        IEnumerable<CardModel> rarePool = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Rarity == CardRarity.Rare);
        List<CardModel> choices = CardFactory.GetDistinctForCombat(
                Owner,
                rarePool,
                AnselmBlankProofPageState.RareOfferCount,
                Owner.RunState.Rng.CombatCardGeneration)
            .ToList();
        if (choices.Count == 0) return;

        CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(choiceContext, choices, Owner, canSkip: false);
        if (chosen is null) return;

        chosen.EnergyCost.SetThisCombat(0);
        await CardPileCmd.Add(chosen, PileType.Hand, CardPilePosition.Bottom, this);
    }
}
