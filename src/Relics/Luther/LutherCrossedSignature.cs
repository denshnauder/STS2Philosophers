using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【划去的署名】 (LutherCrossedSignature):
/// At the start of each turn, you may choose up to 1 card in hand to Exhaust.
/// If you do, gain 1 Energy and draw 1 card.
/// </summary>
public sealed class LutherCrossedSignature : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private LutherCrossedSignatureState _state = new();

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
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
        if (!IsMutable || Owner is null || player != Owner) return;
        await HandleTurnStartAsync(choiceContext);
    }

    internal async Task HandleTurnStartAsync(
        PlayerChoiceContext choiceContext,
        CardModel? preselectedCard = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null) return;
        if (!_state.TryClaimTurnStart()) return;

        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand is null || hand.Count == 0 || skipSelection) return;

        CardModel? selected;
        if (preselectedCard is not null)
        {
            selected = hand.Contains(preselectedCard) ? preselectedCard : null;
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "LUTHER_CROSSED_SIGNATURE.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).FirstOrDefault();
        }

        if (selected is null) return;

        Flash();
        await CardCmd.Exhaust(choiceContext, selected);
        await PlayerCmd.GainEnergy(LutherCrossedSignatureState.EnergyReward, Owner);
        await CardPileCmd.Draw(choiceContext, LutherCrossedSignatureState.DrawReward, Owner);
    }
}
