using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【重印的登记表】 (ButlerReprintedRegistry):
/// At the start of each turn, select 1 card in hand to rewrite its category and reduce its cost by 1 this turn:
/// - Attack -> gain 10 Block when played
/// - Skill -> deal 12 damage to ALL enemies when played
/// - Power -> gain 1 Energy and draw 2 cards when played
/// </summary>
public sealed class ButlerReprintedRegistry : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private ButlerReprintedRegistryState _state = new();
    private CardModel? _rewrittenCardThisTurn;
    private CardType _rewrittenOriginalType;

    internal CardModel? RewrittenCardThisTurn => _rewrittenCardThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _rewrittenCardThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _rewrittenCardThisTurn = null;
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
            _rewrittenCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _rewrittenCardThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await SelectCardToRewriteAsync(choiceContext, player);
    }

    internal async Task<CardModel?> SelectCardToRewriteAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselected = null)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat)
        {
            return null;
        }

        if (!_state.TryClaimSelection())
            return null;

        List<CardModel> candidates = combat.Hand.Cards
            .Where(c => c.Type is CardType.Attack or CardType.Skill or CardType.Power)
            .ToList();
        if (candidates.Count == 0)
            return null;

        CardModel? selected;
        if (preselected is not null)
        {
            selected = candidates.FirstOrDefault(c => ReferenceEquals(c, preselected));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "BUTLER_REPRINTED_REGISTRY.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null) return null;

        Flash();
        _rewrittenCardThisTurn = selected;
        _rewrittenOriginalType = selected.Type;
        return selected;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Card.Owner != Owner
            || _rewrittenCardThisTurn is null || !ReferenceEquals(cardPlay.Card, _rewrittenCardThisTurn)
            || Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        if (!_state.TryClaimPlayBonus())
            return;

        Flash();
        switch (_rewrittenOriginalType)
        {
            case CardType.Attack:
                await CreatureCmd.GainBlock(
                    Owner.Creature,
                    ButlerReprintedRegistryState.AttackBonusBlock,
                    ValueProp.Unpowered,
                    null);
                break;
            case CardType.Skill:
                foreach (Creature enemy in combatState.HittableEnemies.ToArray())
                {
                    await CreatureCmd.Damage(
                        choiceContext,
                        enemy,
                        ButlerReprintedRegistryState.SkillBonusDamage,
                        ValueProp.Unpowered,
                        null,
                        null);
                }
                break;
            case CardType.Power:
                await PlayerCmd.GainEnergy(ButlerReprintedRegistryState.PowerBonusEnergy, Owner);
                await CardPileCmd.Draw(choiceContext, ButlerReprintedRegistryState.PowerBonusDraw, Owner);
                break;
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _rewrittenCardThisTurn is null || !ReferenceEquals(card, _rewrittenCardThisTurn))
        {
            return false;
        }

        modifiedCost = Math.Max(0m, cost - ButlerReprintedRegistryState.CostDiscount);
        return modifiedCost != cost;
    }
}
