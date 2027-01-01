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

namespace STS2Philosophers;

/// <summary>
/// 【对照字模】 (SaussureContrastType):
/// The first time each turn you play 2 consecutive differently-named cards of
/// the same type, choose 1 card of a different type from your draw pile and add
/// it to your hand with 0 cost this turn.
/// </summary>
public sealed class SaussureContrastType : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_freeCardsThisTurn is not null) _freeCardsThisTurn = new(_freeCardsThisTurn, _freeCardsThisTurn.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private SaussureContrastTypeState _state = new();
    private HashSet<CardModel>? _freeCardsThisTurn;
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _freeCardsThisTurn = null;
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _freeCardsThisTurn = null;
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
            _freeCardsThisTurn = null;
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ObserveCardPlayAsync(choiceContext, cardPlay);
    }

    internal async Task<CardModel?> ObserveCardPlayAsync(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        CardModel? preselectedTutor = null)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return null;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return null;

        if (!_state.ObserveCardPlayed((int)cardPlay.Card.Type, cardPlay.Card.Id.Entry))
            return null;

        if (Owner.PlayerCombatState is not { } combat)
            return null;

        List<CardModel> candidates = combat.DrawPile.Cards
            .Where(c => c.Type != cardPlay.Card.Type)
            .ToList();
        if (candidates.Count == 0)
            return null;

        CardModel? chosen = preselectedTutor;
        if (chosen is null)
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "SAUSSURE_CONTRAST_TYPE.selectionPrompt"), 1);
            chosen = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }
        if (chosen is null || !candidates.Contains(chosen))
            return null;

        Flash();
        await CardPileCmd.Add(chosen, PileType.Hand, CardPilePosition.Bottom, this);
        if (!chosen.EnergyCost.CostsX)
        {
            _freeCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
            _freeCardsThisTurn.Add(chosen);
        }
        return chosen;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCardsThisTurn is null || !_freeCardsThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }
}
