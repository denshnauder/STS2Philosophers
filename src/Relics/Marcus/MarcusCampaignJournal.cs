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
/// 【随军手记】 (MarcusCampaignJournal):
/// At the start of each turn, choose 1 card in hand to upgrade for this combat and gain 6 Block.
/// The first time each turn you play an upgraded card, gain 1 Energy and draw 1 card.
/// </summary>
public sealed class MarcusCampaignJournal : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private MarcusCampaignJournalState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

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

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner) return;
        await ApplyTurnStartAsync(choiceContext);
    }

    internal async Task ApplyTurnStartAsync(PlayerChoiceContext choiceContext, CardModel? preselectedCard = null)
    {
        if (!IsMutable || Owner is null) return;
        if (!_state.TryClaimTurnStart()) return;

        Flash();
        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (preselectedCard is not null)
        {
            if (hand is not null && hand.Contains(preselectedCard) && preselectedCard.IsUpgradable)
            {
                CardCmd.Upgrade(preselectedCard);
            }
        }
        else if (hand is not null && hand.Any(card => card.IsUpgradable))
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "MARCUS_CAMPAIGN_JOURNAL.selectionPrompt"), 1, 1);
            var selected = (await CardSelectCmd.FromHand(
                choiceContext, Owner, prefs, card => card.IsUpgradable, this)).FirstOrDefault();
            if (selected is { IsUpgradable: true })
            {
                CardCmd.Upgrade(selected);
            }
        }

        await CreatureCmd.GainBlock(
            Owner.Creature,
            MarcusCampaignJournalState.BlockReward,
            ValueProp.Unpowered,
            cardPlay: null,
            fast: true);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (!_state.TryClaimFirstUpgradedCardPlay(cardPlay.Card.IsUpgraded)) return;

        Flash();
        await PlayerCmd.GainEnergy(MarcusCampaignJournalState.EnergyReward, Owner);
        await CardPileCmd.Draw(choiceContext, MarcusCampaignJournalState.DrawReward, Owner);
    }
}
