using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class HanFeiZhuBiBu : RelicModel
{
    private HanFeiZhuBiBuState _state;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state.CloneCollections();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override bool ShowCounter => CombatManager.Instance.IsInProgress && IsMutable;

    public override int DisplayAmount => IsMutable ? _state.ManualCardsPlayedThisTurn : 0;

    public override string PackedIconPath => "res://STS2Philosophers/images/xunzi_sheng_mo.png";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/xunzi_sheng_mo_outline.png";

    protected override string BigIconPath => "res://STS2Philosophers/images/xunzi_sheng_mo.png";

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int ManualCardsPlayedThisTurn
    {
        get => _state.ManualCardsPlayedThisTurn;
        private set
        {
            AssertMutable();
            _state.RestoreTurnState(
                value,
                _state.HasGrantedEnergyThisTurn,
                _state.HasTriggeredThirdCardReplayThisTurn);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool HasGrantedEnergyThisTurn
    {
        get => _state.HasGrantedEnergyThisTurn;
        private set
        {
            AssertMutable();
            _state.RestoreTurnState(
                _state.ManualCardsPlayedThisTurn,
                value,
                _state.HasTriggeredThirdCardReplayThisTurn);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool HasTriggeredThirdCardReplayThisTurn
    {
        get => _state.HasTriggeredThirdCardReplayThisTurn;
        private set
        {
            AssertMutable();
            _state.RestoreTurnState(
                _state.ManualCardsPlayedThisTurn,
                _state.HasGrantedEnergyThisTurn,
                value);
        }
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        UpdatePresentation();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature))
        {
            _state.BeginTurn();
            UpdatePresentation();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        if (player != Owner || !_state.TryClaimTurnStartEnergy())
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(1m, Owner);
        UpdatePresentation();
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (card.Owner != Owner)
        {
            return playCount;
        }

        bool isManual = IsManualCardPlay(card);
        if (_state.ShouldAddExtraPlayForNextManualCard(ToCardKind(card.Type), isManual))
        {
            return playCount + 1;
        }

        return playCount;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Owner == Owner && _state.TryMarkThirdCardReplayTriggered())
        {
            Flash();
        }

        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner)
        {
            return Task.CompletedTask;
        }

        _state.RecordManualCardPlay(cardPlay.IsAutoPlay, cardPlay.IsFirstInSeries, cardPlay);
        UpdatePresentation();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner)
        {
            return;
        }

        HanFeiZhuBiBuPenalty penalty = _state.EvaluatePenaltyAfterCardPlayed(
            cardPlay.IsAutoPlay,
            cardPlay.IsFirstInSeries,
            cardPlay,
            Owner.Creature.Block);
        UpdatePresentation();

        if (penalty.Kind == HanFeiZhuBiBuPenaltyKind.None || penalty.Amount <= 0)
        {
            return;
        }

        Flash();
        if (penalty.Kind == HanFeiZhuBiBuPenaltyKind.LoseBlock)
        {
            await CreatureCmd.LoseBlock(
                choiceContext,
                Owner.Creature,
                penalty.Amount,
                Owner.Creature);
            return;
        }

        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            penalty.Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature))
        {
            _state.EndTurn();
            UpdatePresentation();
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
        UpdatePresentation();
        return Task.CompletedTask;
    }

    private bool IsManualCardPlay(CardModel card)
    {
        if (RunManager.Instance.ActionExecutor?.CurrentlyRunningAction is not PlayCardAction action)
        {
            return false;
        }

        return ReferenceEquals(action.Player, Owner)
            && ReferenceEquals(action.NetCombatCard.ToCardModelOrNull(), card);
    }

    private static HanFeiZhuBiBuCardKind ToCardKind(CardType cardType) => cardType switch
    {
        CardType.Attack => HanFeiZhuBiBuCardKind.Attack,
        CardType.Skill => HanFeiZhuBiBuCardKind.Skill,
        _ => HanFeiZhuBiBuCardKind.Other,
    };

    private void UpdatePresentation()
    {
        InvokeDisplayAmountChanged();
    }
}
