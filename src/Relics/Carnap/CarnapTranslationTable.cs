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
/// 【翻译对照表】 (CarnapTranslationTable):
/// Each turn you may choose 1 Attack and 1 Skill in your hand (non-X cost) to
/// swap their energy costs for this turn, and increase their damage and Block by
/// +5 this turn.
/// </summary>
public sealed class CarnapTranslationTable : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_swappedCostsThisTurn is not null) _swappedCostsThisTurn = new(_swappedCostsThisTurn, _swappedCostsThisTurn.Comparer);
        if (_boostedCardsThisTurn is not null) _boostedCardsThisTurn = new(_boostedCardsThisTurn, _boostedCardsThisTurn.Comparer);
    }

    private CarnapTranslationTableState _state = new();
    private Dictionary<CardModel, decimal>? _swappedCostsThisTurn;
    private HashSet<CardModel>? _boostedCardsThisTurn;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _swappedCostsThisTurn = null;
        _boostedCardsThisTurn = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _swappedCostsThisTurn = null;
        _boostedCardsThisTurn = null;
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
            _swappedCostsThisTurn = null;
            _boostedCardsThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await HandleTurnSwapAsync(choiceContext, player);
    }

    internal async Task<bool> HandleTurnSwapAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedAttack = null,
        CardModel? preselectedSkill = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || !_state.TryClaimTurnSwap())
        {
            return false;
        }

        if (skipSelection)
            return false;

        List<CardModel> attacks = combat.Hand.Cards
            .Where(c => c.Type == CardType.Attack && !c.EnergyCost.CostsX)
            .ToList();
        List<CardModel> skills = combat.Hand.Cards
            .Where(c => c.Type == CardType.Skill && !c.EnergyCost.CostsX)
            .ToList();

        if (attacks.Count == 0 || skills.Count == 0)
            return false;

        CardModel? chosenAttack = preselectedAttack;
        if (chosenAttack is null)
        {
            var atkPrefs = new CardSelectorPrefs(
                new LocString("relics", "CARNAP_TRANSLATION_TABLE.selectAttackPrompt"), 0, 1);
            chosenAttack = (await CardSelectCmd.FromSimpleGrid(choiceContext, attacks, Owner, atkPrefs)).FirstOrDefault();
        }
        if (chosenAttack is null || !attacks.Contains(chosenAttack))
            return false;

        CardModel? chosenSkill = preselectedSkill;
        if (chosenSkill is null)
        {
            var sklPrefs = new CardSelectorPrefs(
                new LocString("relics", "CARNAP_TRANSLATION_TABLE.selectSkillPrompt"), 0, 1);
            chosenSkill = (await CardSelectCmd.FromSimpleGrid(choiceContext, skills, Owner, sklPrefs)).FirstOrDefault();
        }
        if (chosenSkill is null || !skills.Contains(chosenSkill))
            return false;

        decimal atkCost = Math.Max(0m, chosenAttack.EnergyCost.GetWithModifiers(CostModifiers.None));
        decimal sklCost = Math.Max(0m, chosenSkill.EnergyCost.GetWithModifiers(CostModifiers.None));

        _swappedCostsThisTurn ??= new(ReferenceEqualityComparer.Instance);
        _swappedCostsThisTurn[chosenAttack] = sklCost;
        _swappedCostsThisTurn[chosenSkill] = atkCost;

        _boostedCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
        _boostedCardsThisTurn.Add(chosenAttack);
        _boostedCardsThisTurn.Add(chosenSkill);

        Flash();
        return true;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _swappedCostsThisTurn is null || !_swappedCostsThisTurn.TryGetValue(card, out decimal swapped))
        {
            return false;
        }
        modifiedCost = swapped;
        return modifiedCost != cost;
    }

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(dealer, Owner.Creature)
            || cardSource is null || _boostedCardsThisTurn is null
            || !_boostedCardsThisTurn.Contains(cardSource))
        {
            return 0m;
        }
        return CarnapTranslationTableState.SwapBonusAmount;
    }

    public override decimal ModifyBlockAdditive(
        Creature target,
        decimal block,
        ValueProp props,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(target, Owner.Creature)
            || cardSource is null || _boostedCardsThisTurn is null
            || !_boostedCardsThisTurn.Contains(cardSource))
        {
            return 0m;
        }
        return CarnapTranslationTableState.SwapBonusAmount;
    }
}
