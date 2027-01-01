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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【双面辩筹】 (ProtagorasDualCounter):
/// 每回合开始时，同时检视抽牌堆顶与堆底各1张牌，选1张加入手中（本回合耗能减1），
/// 另一张弃置并使你获得5点拉伸。
/// </summary>
public sealed class ProtagorasDualCounter : RelicModel
{
    private ProtagorasDualCounterState _state = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/socrates_balance_weight_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/socrates_balance_weight.svg";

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
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnStart()) return;
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0) return;

        CardModel top = combat.DrawPile.Cards[0];
        CardModel bottom = combat.DrawPile.Cards[^1];

        Flash();
        if (ReferenceEquals(top, bottom))
        {
            if (!top.EnergyCost.CostsX) top.EnergyCost.AddThisTurn(-1);
            await CardPileCmd.Add(top, PileType.Hand, CardPilePosition.Bottom, this);
            return;
        }

        var prefs = new CardSelectorPrefs(
            new LocString("relics", "PROTAGORAS_DUAL_COUNTER.choosePrompt"), 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
            choiceContext, [top, bottom], Owner, prefs)).FirstOrDefault();
        CardModel chosen = picked ?? top;
        CardModel discarded = ReferenceEquals(chosen, top) ? bottom : top;

        if (!chosen.EnergyCost.CostsX) chosen.EnergyCost.AddThisTurn(-1);
        await CardPileCmd.Add(chosen, PileType.Hand, CardPilePosition.Bottom, this);
        await CardPileCmd.Add(discarded, PileType.Discard, CardPilePosition.Bottom, this);
        await PowerCmd.Apply<StretchPower>(
            choiceContext, Owner.Creature, ProtagorasDualCounterState.DiscardStretch, Owner.Creature, null);
    }
}
