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
/// 【叠合的图样】 (PlotinusLayeredPattern):
/// 每回合你首次依次打出技能牌、攻击牌、技能牌时，将这3张牌中耗能最高的1张复制1张0费临时升级副本加入手中（打出后消耗），
/// 并获得6点格挡。
/// </summary>
public sealed class PlotinusLayeredPattern : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private PlotinusLayeredPatternState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_balance_weight_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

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

        if (!_state.ObserveCardPlayed(cardPlay.Card, out CardModel? highest) || highest is null)
            return;

        Flash();
        if (Owner.Creature.CombatState is CombatState combatState)
        {
            CardModel canonical = ModelDb.GetById<CardModel>(highest.Id);
            CardModel copy = combatState.CreateCard(canonical, Owner);
            if (copy.IsUpgradable) CardCmd.Upgrade(copy);
            copy.EnergyCost.SetThisCombat(0);
            CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
            await CardPileCmd.Add(copy, PileType.Hand, CardPilePosition.Bottom, this);
        }
        await CreatureCmd.GainBlock(
            Owner.Creature, PlotinusLayeredPatternState.SequenceBlock, ValueProp.Unpowered, null, fast: true);
    }
}
