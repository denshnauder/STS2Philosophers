using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【新量表】 (KuhnNewScale):
/// 每场战斗开始时，将你牌组中所有非基础牌在本场战斗中升级；
/// 每回合你首次打出一张耗能为0或1的牌时，使你手牌中1张耗能最高的牌本回合耗能变为0并获得8点格挡。
/// </summary>
public sealed class KuhnNewScale : RelicModel
{
    private KuhnNewScaleState _state = new();
    private HashSet<CardPlay>? _callbacks;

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
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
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
            _state.BeginTurn();
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimCombatStartUpgrade())
            return Task.CompletedTask;

        bool anyUpgraded = false;
        foreach (CardModel card in combat.AllCards)
        {
            if (card.Rarity != CardRarity.Basic && card.IsUpgradable)
            {
                CardCmd.Upgrade(card);
                anyUpgraded = true;
            }
        }
        if (anyUpgraded)
            Flash();

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        int effectiveCost = Math.Max(cardPlay.Resources.EnergySpent, cardPlay.Resources.EnergyValue);
        if (cardPlay.Card.EnergyCost.CostsX || !_state.TryClaimLowCostPlay(effectiveCost))
            return;

        Flash();
        if (Owner.PlayerCombatState is { } combat)
        {
            CardModel? highest = combat.Hand.Cards
                .Where(c => !c.EnergyCost.CostsX)
                .OrderByDescending(c => c.EnergyCost.GetWithModifiers(CostModifiers.All))
                .FirstOrDefault();
            if (highest is not null)
            {
                highest.EnergyCost.SetThisTurnOrUntilPlayed(0);
            }
        }

        await CreatureCmd.GainBlock(
            Owner.Creature,
            KuhnNewScaleState.BlockAmount,
            ValueProp.Unpowered,
            null);
    }
}
