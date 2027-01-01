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
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【封箱蜡印】 (GorgiasSealedWaxStamp):
/// Before drawing each turn, you may declare whether the top card of your draw
/// pile is an Attack, Skill, or Power. If right, immediately play it for free
/// (non-X cost); if wrong, discard it and gain 6 Vigor and 6 Stretch.
/// </summary>
public sealed class GorgiasSealedWaxStamp : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
    }

    private GorgiasSealedWaxStampState _state = new();

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/aristotle_category_tablet_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/aristotle_category_tablet.svg";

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

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        await HandleTurnDeclarationAsync(choiceContext, player);
    }

    internal async Task<bool?> HandleTurnDeclarationAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardType? preselectedDeclaration = null,
        bool skipDeclaration = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.PlayerCombatState is not { } combat
            || combat.DrawPile.Cards.Count == 0
            || !_state.TryClaimTurnDeclaration())
        {
            return null;
        }

        if (skipDeclaration)
            return null;

        CardType? declared = preselectedDeclaration;
        if (declared is null && Owner.Creature.CombatState is CombatState cs)
        {
            List<CardModel> options =
            [
                cs.CreateCard(ModelDb.Card<StrikeIronclad>(), Owner),
                cs.CreateCard(ModelDb.Card<DefendIronclad>(), Owner),
                cs.CreateCard(ModelDb.Card<Inflame>(), Owner),
            ];
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "GORGIAS_SEALED_WAX_STAMP.selectionPrompt"), 0, 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, options, Owner, prefs)).FirstOrDefault();
            declared = picked?.Type;
        }

        if (declared is null)
            return null;

        CardModel top = combat.DrawPile.Cards[0];
        Flash();

        if (top.Type == declared.Value)
        {
            if (!top.EnergyCost.CostsX)
            {
                Creature? target = null;
                if (top.TargetType == TargetType.AnyEnemy && Owner.Creature.CombatState is { } cState)
                {
                    target = cState.HittableEnemies.FirstOrDefault(e => e.IsAlive);
                }
                await CardCmd.AutoPlay(choiceContext, top, target);
            }
            return true;
        }

        await CardPileCmd.Add(top, PileType.Discard, CardPilePosition.Top, this);
        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            Owner.Creature,
            GorgiasSealedWaxStampState.MissVigorAmount,
            Owner.Creature,
            null);
        await PowerCmd.Apply<StretchPower>(
            choiceContext,
            Owner.Creature,
            GorgiasSealedWaxStampState.MissStretchAmount,
            Owner.Creature,
            null);
        return false;
    }
}
