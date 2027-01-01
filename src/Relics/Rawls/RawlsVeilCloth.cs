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
/// 【遮名布】 (RawlsVeilCloth):
/// At the start of each turn before drawing cards, you may designate 1 guarantee card
/// in your draw pile. After drawing normally:
/// - If you did not draw it (exact card instance), add it to your hand and gain 8 Block.
/// - If you did draw it, the first time you play it this turn its Energy cost becomes 0
///   (excluding X-cost cards).
/// </summary>
public sealed class RawlsVeilCloth : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private RawlsVeilClothState _state = new();
    private CardModel? _designatedCard;
    private CardModel? _freeOnFirstPlayCard;
    private HashSet<CardPlay>? _callbacks;

    internal CardModel? DesignatedCard => _designatedCard;
    internal CardModel? FreeOnFirstPlayCard => _freeOnFirstPlayCard;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _designatedCard = null;
        _freeOnFirstPlayCard = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _designatedCard = null;
        _freeOnFirstPlayCard = null;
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
            _designatedCard = null;
            _freeOnFirstPlayCard = null;
            _callbacks = null;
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
            _state.EndTurn();
            _designatedCard = null;
            _freeOnFirstPlayCard = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        await DesignateGuaranteeCardAsync(choiceContext, player);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await ResolveGuaranteeAfterDrawAsync(choiceContext, player);
    }

    internal async Task<CardModel?> DesignateGuaranteeCardAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedCard = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || player != Owner || skipSelection)
            return null;
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0)
            return null;

        List<CardModel> candidates = combat.DrawPile.Cards.ToList();
        CardModel? selected;
        if (preselectedCard is not null)
        {
            selected = candidates.FirstOrDefault(c => ReferenceEquals(c, preselectedCard));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "RAWLS_VEIL_CLOTH.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null || !_state.TryRecordDesignation())
            return null;

        _designatedCard = selected;
        Flash();
        return selected;
    }

    internal async Task<RawlsVeilResolution> ResolveGuaranteeAfterDrawAsync(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        if (!IsMutable || Owner is null || player != Owner || _designatedCard is not { } target)
            return RawlsVeilResolution.None;
        if (Owner.PlayerCombatState is not { } combat)
            return RawlsVeilResolution.None;

        // Check exact card instance in hand, not card ID (same-name distinct copy does not count).
        bool wasDrawnNormally = combat.Hand.Cards.Any(c => ReferenceEquals(c, target));
        RawlsVeilResolution resolution = _state.ResolvePostDraw(wasDrawnNormally, target.EnergyCost.CostsX);

        switch (resolution)
        {
            case RawlsVeilResolution.MissAddToHandAndBlock:
                Flash();
                if (!combat.Hand.Cards.Any(c => ReferenceEquals(c, target)))
                {
                    await CardPileCmd.Add(target, PileType.Hand, CardPilePosition.Bottom, this);
                }
                await CreatureCmd.GainBlock(
                    Owner.Creature,
                    RawlsVeilClothState.GuaranteeMissBlock,
                    ValueProp.Unpowered,
                    cardPlay: null,
                    fast: true);
                break;

            case RawlsVeilResolution.HitFreeFirstPlay:
                Flash();
                _freeOnFirstPlayCard = target;
                break;

            case RawlsVeilResolution.HitXCostNoDiscount:
                _freeOnFirstPlayCard = null;
                break;
        }

        return resolution;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner
            || _freeOnFirstPlayCard is null || !ReferenceEquals(card, _freeOnFirstPlayCard)
            || card.EnergyCost.CostsX || !_state.FreePlayPendingThisTurn)
        {
            return false;
        }

        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner)
            return Task.CompletedTask;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return Task.CompletedTask;

        if (_freeOnFirstPlayCard is not null && ReferenceEquals(cardPlay.Card, _freeOnFirstPlayCard))
        {
            _state.TryConsumeFreePlay();
            _freeOnFirstPlayCard = null;
        }

        return Task.CompletedTask;
    }
}
