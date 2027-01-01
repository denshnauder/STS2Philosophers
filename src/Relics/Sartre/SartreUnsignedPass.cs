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
/// 【未署名的通行证】 (SartreUnsignedPass):
/// 每回合开始时可自行宣告本回合禁用攻击牌或技能牌之一；
/// 若守约，回合末从弃牌堆任选2张牌加入手中并保留至下回合，且获得1层缓冲（每场战斗至多3次）。
/// </summary>
public sealed class SartreUnsignedPass : RelicModel
{
    private SartreUnsignedPassState _state = new();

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
        if (!_state.TryBeginDeclaration()) return;
        if (Owner.Creature.CombatState is not CombatState cs) return;

        CardModel banAttackOption = cs.CreateCard(ModelDb.Card<StrikeIronclad>(), Owner);
        CardModel banSkillOption = cs.CreateCard(ModelDb.Card<DefendIronclad>(), Owner);
        var prefs = new CardSelectorPrefs(
            new LocString("relics", "SARTRE_UNSIGNED_PASS.banPrompt"), 0, 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
            choiceContext, [banAttackOption, banSkillOption], Owner, prefs)).FirstOrDefault();
        if (picked is null) return;

        _state.DeclareBan(ReferenceEquals(picked, banSkillOption) ? CardType.Skill : CardType.Attack);
        Flash();
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(card.Owner, Owner)
            && _state.IsCardTypeBanned(card.Type))
        {
            return false;
        }
        return true;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(cardPlay.Player, Owner))
            _state.ObserveCardPlayed(cardPlay.Card.Type);
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimEndOfTurnReward()) return;

        Flash();
        if (Owner.PlayerCombatState is { } combat && combat.DiscardPile.Cards.Count > 0)
        {
            List<CardModel> discardCards = combat.DiscardPile.Cards.ToList();
            int count = Math.Min(SartreUnsignedPassState.ReturnDiscardCount, discardCards.Count);
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "SARTRE_UNSIGNED_PASS.returnPrompt"), count);
            IEnumerable<CardModel> picked = await CardSelectCmd.FromSimpleGrid(
                choiceContext, discardCards, Owner, prefs);
            foreach (CardModel card in picked)
            {
                await CardPileCmd.Add(card, PileType.Hand, CardPilePosition.Bottom, this);
                card.GiveSingleTurnRetain();
            }
        }
        await PowerCmd.Apply<BufferPower>(
            choiceContext, Owner.Creature, SartreUnsignedPassState.RewardBuffer, Owner.Creature, null);
    }
}
