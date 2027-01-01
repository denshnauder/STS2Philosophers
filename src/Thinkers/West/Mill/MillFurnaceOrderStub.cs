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
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class MillFurnaceOrderStub : RelicModel
{
    private MillFurnaceOrderStubState _state;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool HasGrantedEnergyThisTurn
    {
        get => _state.HasGrantedEnergyThisTurn;
        private set
        {
            AssertMutable();
            _state.Restore(value, _state.HasTriggeredHarmResponseThisTurn);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool HasTriggeredHarmResponseThisTurn
    {
        get => _state.HasTriggeredHarmResponseThisTurn;
        private set
        {
            AssertMutable();
            _state.Restore(_state.HasGrantedEnergyThisTurn, value);
        }
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || player != Owner || !_state.TryClaimTurnStartEnergy()) return;
        Flash();
        await PlayerCmd.GainEnergy(MillFurnaceOrderStubState.EnergyAmount, Owner);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (!IsMutable || Owner is null || target != Owner.Creature) return;
        if (dealer is null || dealer == Owner.Creature || dealer.Side != CombatSide.Enemy || !dealer.IsAlive) return;
        // Fully blocked hits deal 0 unblocked damage and must not trigger or spend the per-turn budget.
        if (result.UnblockedDamage <= 0 || result.WasFullyBlocked) return;
        if (!_state.TryClaimHarmResponse()) return;

        Flash();
        await PowerCmd.Apply<WeakPower>(choiceContext, dealer, MillFurnaceOrderStubState.WeakAmount, Owner.Creature, null);
        await CardPileCmd.Draw(choiceContext, MillFurnaceOrderStubState.DrawAmount, Owner);
    }

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPile, AbstractModel? clonedBy)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner) return;
        if (oldPile != PileType.None || card.Type != CardType.Status) return;
        Creature? enemySource = ResolveEnemySource(clonedBy);
        if (enemySource is null || !enemySource.IsAlive) return;
        if (!_state.TryClaimHarmResponse()) return;

        Flash();
        var ctx = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<WeakPower>(ctx, enemySource, MillFurnaceOrderStubState.WeakAmount, Owner.Creature, null);
        await CardPileCmd.Draw(ctx, MillFurnaceOrderStubState.DrawAmount, Owner);
    }

    private Creature? ResolveEnemySource(AbstractModel? source)
    {
        if (source is MonsterModel monster && monster.Creature is { Side: CombatSide.Enemy, IsAlive: true })
            return monster.Creature;
        if (source is PowerModel power && power.Owner is { Side: CombatSide.Enemy, IsAlive: true })
            return power.Owner;
        // Player-sourced cards/relics/potions must never trigger enemy status-injection response.
        if (source is CardModel or RelicModel or PotionModel)
            return null;
        if (source is null && Owner?.Creature.CombatState is { CurrentSide: CombatSide.Enemy } combat)
            return combat.Enemies.FirstOrDefault(e => e.IsAlive);
        return null;
    }
}
