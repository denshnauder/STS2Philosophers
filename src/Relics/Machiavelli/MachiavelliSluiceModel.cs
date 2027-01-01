using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【水闸模型】 (MachiavelliSluiceModel):
/// 每回合结束时，若场上有敌人无攻击意图，你获得6层覆甲并可保留至多2张手牌；
/// 每当有敌人意图攻击时，你获得8点荆棘，且手中每有1张被保留的牌额外获得1点能量（至多2点）。
/// </summary>
public sealed class MachiavelliSluiceModel : RelicModel
{
    private MachiavelliSluiceModelState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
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
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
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
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.Creature.CombatState is not { } cs)
            return;

        bool anyAttacking = cs.Enemies.Any(e => e.IsAlive
            && e.Monster?.NextMove?.Intents.Any(i => i.IntentType == IntentType.Attack) == true);

        (bool triggered, int bonusEnergy) = _state.EvaluateTurnStart(anyAttacking);
        if (!triggered)
            return;

        Flash();
        await PowerCmd.Apply<ThornsPower>(
            choiceContext,
            Owner.Creature,
            MachiavelliSluiceModelState.ThornsAmount,
            Owner.Creature,
            null);
        if (bonusEnergy > 0)
        {
            await PlayerCmd.GainEnergy(bonusEnergy, Owner);
        }
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.Creature.CombatState is not { } cs
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnEnd())
            return;

        bool anyNonAttacking = cs.Enemies.Any(e => e.IsAlive
            && e.Monster?.NextMove?.Intents.Any(i => i.IntentType == IntentType.Attack) != true);
        if (!anyNonAttacking)
            return;

        Flash();
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            MachiavelliSluiceModelState.PlatingAmount,
            Owner.Creature,
            null);

        List<CardModel> candidates = combat.Hand.Cards.Where(c => !c.ShouldRetainThisTurn).ToList();
        if (candidates.Count == 0)
            return;

        int maxPick = Math.Min(MachiavelliSluiceModelState.MaxRetainCards, candidates.Count);
        var prefs = new CardSelectorPrefs(
            new LocString("relics", "MACHIAVELLI_SLUICE_MODEL.retainPrompt"), 0, maxPick);
        List<CardModel> picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).ToList();
        foreach (CardModel card in picked)
            card.GiveSingleTurnRetain();
        _state.RecordRetainedCards(picked.Count);
    }
}
