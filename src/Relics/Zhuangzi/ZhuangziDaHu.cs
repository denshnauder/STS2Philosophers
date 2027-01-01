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
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

public sealed class ZhuangziDaHu : RelicModel
{
    private const int MaximumCardsPlayed = 2;
    private const decimal EnergyReward = 2m;
    private const decimal DexterityReward = 3m;

    private ZhuangziDaHuState _zhuangziDaHu;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _zhuangziDaHu.CloneCollections();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/zhuangzi_da_hu.png";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/zhuangzi_da_hu_outline.png";

    protected override string BigIconPath => "res://STS2Philosophers/images/zhuangzi_da_hu.png";

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int CardsPlayedThisTurn
    {
        get => _zhuangziDaHu.CardsPlayedThisTurn;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestoreCardsPlayedThisTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastStartedTurn
    {
        get => _zhuangziDaHu.LastStartedTurn;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestoreLastStartedTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastEvaluatedTurn
    {
        get => _zhuangziDaHu.LastEvaluatedTurn;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestoreLastEvaluatedTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int PendingRewardTurn
    {
        get => _zhuangziDaHu.PendingRewardTurn;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestorePendingRewardTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int PendingTurnStartRewardTurn
    {
        get => _zhuangziDaHu.PendingTurnStartRewardTurn;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestorePendingTurnStartRewardTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int DiscountedPlaysRemaining
    {
        get => _zhuangziDaHu.DiscountedPlaysRemaining;
        private set
        {
            AssertMutable();
            _zhuangziDaHu.RestoreDiscountedPlaysRemaining(value);
        }
    }

    public override Task BeforeCombatStart()
    {
        _zhuangziDaHu.BeginCombat();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player
            && participants.Contains(Owner.Creature)
            && Owner.PlayerCombatState is { } playerCombatState)
        {
            _zhuangziDaHu.BeginPlayerTurn(playerCombatState.TurnNumber);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        PlayerCombatState? combatState = Owner.PlayerCombatState;
        if (player != Owner
            || combatState is null
            || !_zhuangziDaHu.TryTakePendingTurnStartReward(combatState.TurnNumber))
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(EnergyReward, Owner);
        await PowerCmd.Apply<ZhuangziDaHuTemporaryDexterityPower>(
            choiceContext,
            Owner.Creature,
            DexterityReward,
            Owner.Creature,
            null);
    }

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal cost,
        out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (card.Owner != Owner
            || card.EnergyCost.CostsX
            || !_zhuangziDaHu.CanDiscountFirstCard)
        {
            return false;
        }

        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (card.Owner != Owner || !_zhuangziDaHu.CanTriggerFirstCardReplay)
        {
            return playCount;
        }

        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner == Owner && _zhuangziDaHu.TryConsumeFirstCardReplay())
        {
            Flash();
        }

        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner && cardPlay.IsFirstInSeries)
        {
            _zhuangziDaHu.ConsumeFirstCardBonusOnPlay();
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner)
        {
            _zhuangziDaHu.RecordCardPlayed(cardPlay, cardPlay.IsFirstInSeries);
        }

        return Task.CompletedTask;
    }

    public override Task BeforeFlush(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        PlayerCombatState? combatState = Owner.PlayerCombatState;
        if (player != Owner
            || combatState is null
            || !_zhuangziDaHu.TryQualifyTurn(
                combatState.TurnNumber,
                MaximumCardsPlayed))
        {
            return Task.CompletedTask;
        }

        foreach (CardModel card in combatState.Hand.Cards)
        {
            CardCmd.ApplySingleTurnRetain(card);
        }

        Flash();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _zhuangziDaHu.EndCombat();
        return Task.CompletedTask;
    }
}

public sealed class ZhuangziDaHuTemporaryDexterityPower : TemporaryDexterityPower
{
    public override AbstractModel OriginModel => ModelDb.Relic<ZhuangziDaHu>();

    protected override bool IsVisibleInternal => false;
}
