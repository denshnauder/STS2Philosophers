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
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【议事席签】 (HabermasCouncilPlacard):
/// 每场战斗开始时，从3张随机稀有牌中选择1张加入手中（本回合耗能变为0）；
/// 每回合每当你打出本回合尚未打出过的牌型（攻击、技能或能力）时，回复2点生命并获得6点格挡。
/// </summary>
public sealed class HabermasCouncilPlacard : RelicModel
{
    private HabermasCouncilPlacardState _state = new();
    private HashSet<CardPlay>? _callbacks;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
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
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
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
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || Owner.Creature.CombatState is not { } combatState
            || !_state.TryClaimCombatStart())
            return;

        List<CardModel> pool = Owner.Character.CardPool.AllCards
            .Where(c => c.Rarity == CardRarity.Rare)
            .ToList();
        if (pool.Count == 0)
        {
            pool = ModelDb.CardPool<ColorlessCardPool>().AllCards
                .Where(c => c.Rarity == CardRarity.Rare)
                .ToList();
        }
        if (pool.Count == 0)
            return;

        List<CardModel> choices = [];
        int count = Math.Min(3, pool.Count);
        for (int i = 0; i < count; i++)
        {
            int idx = Owner.RunState?.Rng.CombatCardGeneration.NextInt(pool.Count) ?? 0;
            CardModel canonical = pool[Math.Clamp(idx, 0, pool.Count - 1)];
            pool.RemoveAt(Math.Clamp(idx, 0, pool.Count - 1));
            choices.Add(combatState.CreateCard(canonical, Owner));
        }

        Flash();
        var prefs = new CardSelectorPrefs(
            new LocString("relics", "HABERMAS_COUNCIL_PLACARD.selectionPrompt"), 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, choices, Owner, prefs)).FirstOrDefault();
        if (picked is not null)
        {
            await CardPileCmd.Add(picked, PileType.Hand);
            picked.EnergyCost.SetThisTurnOrUntilPlayed(0);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner))
            return;

        if (cardPlay.Card.Type is not (CardType.Attack or CardType.Skill or CardType.Power))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay))
            return;

        if (!_state.TryClaimCardType((int)cardPlay.Card.Type))
            return;

        Flash();
        await CreatureCmd.Heal(Owner.Creature, HabermasCouncilPlacardState.HealAmount);
        await CreatureCmd.GainBlock(
            Owner.Creature,
            HabermasCouncilPlacardState.BlockAmount,
            ValueProp.Unpowered,
            null);
    }
}
