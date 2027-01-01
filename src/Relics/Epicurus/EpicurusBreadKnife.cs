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
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

/// <summary>
/// 【分面包的小刀】 (EpicurusBreadKnife):
/// Whenever you enter a Rest Site, you may remove 1 Common card from your deck and heal 10 HP.
/// In combat, if you play 3 or fewer cards in a turn, heal 3 HP and gain 8 Plating at turn end.
/// </summary>
public sealed class EpicurusBreadKnife : RelicModel
{
    private EpicurusBreadKnifeState _state = new();
    private HashSet<CardPlay>? _callbacks;
    private int _lastRestSiteFloor = -1;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastRestSiteFloor
    {
        get => _lastRestSiteFloor;
        private set { AssertMutable(); _lastRestSiteFloor = value; }
    }

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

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

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return Task.CompletedTask;
        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (_callbacks.Add(cardPlay))
            _state.ObserveCardPlayed();
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnEnd()) return;

        Flash();
        await CreatureCmd.Heal(Owner.Creature, EpicurusBreadKnifeState.TurnEndHeal);
        await PowerCmd.Apply<PlatingPower>(
            choiceContext,
            Owner.Creature,
            EpicurusBreadKnifeState.TurnEndPlating,
            Owner.Creature,
            null);
    }

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        if (!IsMutable || Owner is null || room is not RestSiteRoom) return;
        int currentFloor = Owner.RunState.TotalFloor;
        if (_lastRestSiteFloor == currentFloor) return;
        _lastRestSiteFloor = currentFloor;

        Flash();
        await CreatureCmd.Heal(Owner.Creature, EpicurusBreadKnifeState.RestSiteHeal);

        List<CardModel> commons = Owner.Deck.Cards
            .Where(c => c.Rarity == CardRarity.Common)
            .ToList();
        if (commons.Count == 0) return;

        var prefs = new CardSelectorPrefs(
            new LocString("relics", "EPICURUS_BREAD_KNIFE.removePrompt"), 0, 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
            new BlockingPlayerChoiceContext(), commons, Owner, prefs)).FirstOrDefault();
        if (picked is not null)
            await CardPileCmd.RemoveFromDeck(picked);
    }
}
