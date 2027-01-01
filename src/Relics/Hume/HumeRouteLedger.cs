using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【航路记录册】 (HumeRouteLedger):
/// - LimitedInference (有限推断): First active draw each turn, predict Attack/Skill/Power;
///   if correct, gain 1 Energy and add an upgraded 0-cost temporary copy to hand.
/// - EmpiricalBoundary / EmpiricalBoundaryWithBlock (经验边界): Before drawing each turn, inspect top 3
///   cards of draw pile and move any to bottom; first time this turn playing an inspected drawn card,
///   gain 1 Energy (and 8 Block on Act 2 variant).
/// </summary>
public sealed class HumeRouteLedger : RelicModel
{
    public override MegaCrit.Sts2.Core.Localization.LocString Title
    {
        get
        {
            var title = base.Title;
            DynamicVars.AddTo(title);
            return title;
        }
    }

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_freeCopiesThisTurn is not null) _freeCopiesThisTurn = new(_freeCopiesThisTurn, _freeCopiesThisTurn.Comparer);
        if (_inspectedKeptTopCards is not null) _inspectedKeptTopCards = new(_inspectedKeptTopCards, _inspectedKeptTopCards.Comparer);
        if (_drawnInspectedCardsThisTurn is not null) _drawnInspectedCardsThisTurn = new(_drawnInspectedCardsThisTurn, _drawnInspectedCardsThisTurn.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private const string TitleSuffixVarName = "HumeTitleSuffix";
    private const string EffectBodyVarName = "HumeEffectBody";

    private HumeRouteLedgerState _state = new();
    private string _ledgerVariantPayload = "limited_inference";
    private HashSet<CardModel>? _freeCopiesThisTurn;
    private HashSet<CardModel>? _inspectedKeptTopCards;
    private HashSet<CardModel>? _drawnInspectedCardsThisTurn;
    private HashSet<CardPlay>? _callbacks;

    [SavedProperty]
    public string LedgerVariantPayload
    {
        get => _ledgerVariantPayload;
        set
        {
            AssertMutable();
            _ledgerVariantPayload = HumeRouteLedgerState.EncodeVariant(
                HumeRouteLedgerState.ParseVariant(value));
            SyncDynamicVars();
        }
    }

    internal HumeRouteLedgerVariant ResolveVariant() =>
        HumeRouteLedgerState.ParseVariant(_ledgerVariantPayload);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        ClearTurnSets();
        SyncDynamicVars();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        ClearTurnSets();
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
            ClearTurnSets();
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
            _freeCopiesThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (ResolveVariant() is HumeRouteLedgerVariant.EmpiricalBoundary or HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock)
        {
            await HandleBoundaryInspectAsync(choiceContext, player);
        }
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(player, Owner)
            && _inspectedKeptTopCards is not null && Owner.PlayerCombatState is { } combat)
        {
            _drawnInspectedCardsThisTurn = new(ReferenceEqualityComparer.Instance);
            foreach (CardModel c in combat.Hand.Cards)
            {
                if (_inspectedKeptTopCards.Contains(c))
                    _drawnInspectedCardsThisTurn.Add(c);
            }
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(card.Owner, Owner)) return;
        if (ResolveVariant() != HumeRouteLedgerVariant.LimitedInference || fromHandDraw) return;
        await HandleLimitedInferenceDrawAsync(choiceContext, card);
    }

    internal async Task<bool> HandleLimitedInferenceDrawAsync(
        PlayerChoiceContext choiceContext,
        CardModel drawnCard,
        CardType? preselectedPrediction = null,
        bool skipPrediction = false)
    {
        if (!IsMutable || Owner is null || ResolveVariant() != HumeRouteLedgerVariant.LimitedInference)
            return false;
        if (skipPrediction || !_state.TryClaimLimitedInference())
            return false;

        CardType? predicted = preselectedPrediction;
        if (predicted is null && Owner.Creature.CombatState is CombatState cs)
        {
            List<CardModel> options =
            [
                cs.CreateCard(ModelDb.Card<StrikeIronclad>(), Owner),
                cs.CreateCard(ModelDb.Card<DefendIronclad>(), Owner),
                cs.CreateCard(ModelDb.Card<Inflame>(), Owner),
            ];
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "HUME_ROUTE_LEDGER.limited_inference.selectionPrompt"), 0, 1);
            CardModel? picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, options, Owner, prefs)).FirstOrDefault();
            predicted = picked?.Type;
        }

        if (predicted is null || predicted != drawnCard.Type)
            return false;

        Flash();
        await PlayerCmd.GainEnergy(HumeRouteLedgerState.EnergyReward, Owner);
        if (Owner.Creature.CombatState is CombatState combatState)
        {
            CardModel canonical = ModelDb.GetById<CardModel>(drawnCard.Id);
            CardModel copy = combatState.CreateCard(canonical, Owner);
            if (copy.IsUpgradable)
                CardCmd.Upgrade(copy);
            await CardPileCmd.Add(copy, PileType.Hand, CardPilePosition.Bottom, this);
            if (!copy.EnergyCost.CostsX)
            {
                _freeCopiesThisTurn ??= new(ReferenceEqualityComparer.Instance);
                _freeCopiesThisTurn.Add(copy);
            }
        }
        return true;
    }

    internal async Task<IReadOnlyList<CardModel>> HandleBoundaryInspectAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel>? preselectedToBottom = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() is not (HumeRouteLedgerVariant.EmpiricalBoundary or HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock)
            || !_state.TryClaimBoundaryInspect())
        {
            return Array.Empty<CardModel>();
        }
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0)
            return Array.Empty<CardModel>();

        List<CardModel> topThree = combat.DrawPile.Cards.Take(HumeRouteLedgerState.BoundaryInspectCount).ToList();
        List<CardModel> movedToBottom;
        if (skipSelection)
        {
            movedToBottom = [];
        }
        else if (preselectedToBottom is not null)
        {
            movedToBottom = preselectedToBottom
                .Where(c => topThree.Any(t => ReferenceEquals(t, c)))
                .ToList();
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "HUME_ROUTE_LEDGER.empirical_boundary.selectionPrompt"),
                0,
                topThree.Count);
            movedToBottom = (await CardSelectCmd.FromSimpleGrid(choiceContext, topThree, Owner, prefs)).ToList();
        }

        foreach (CardModel c in movedToBottom)
            combat.DrawPile.MoveToBottomInternal(c);

        _inspectedKeptTopCards = new(ReferenceEqualityComparer.Instance);
        foreach (CardModel c in topThree)
        {
            if (!movedToBottom.Any(m => ReferenceEquals(m, c)))
                _inspectedKeptTopCards.Add(c);
        }
        if (movedToBottom.Count > 0) Flash();
        return movedToBottom;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || _freeCopiesThisTurn is null || !_freeCopiesThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        HumeRouteLedgerVariant variant = ResolveVariant();
        if (variant is not (HumeRouteLedgerVariant.EmpiricalBoundary or HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock))
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (_drawnInspectedCardsThisTurn is null || !_drawnInspectedCardsThisTurn.Contains(cardPlay.Card))
            return;
        if (!_state.TryClaimBoundaryReward()) return;

        Flash();
        await PlayerCmd.GainEnergy(HumeRouteLedgerState.EnergyReward, Owner);
        if (variant == HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock)
        {
            await CreatureCmd.GainBlock(
                Owner.Creature,
                HumeRouteLedgerState.BoundaryAct2BlockReward,
                ValueProp.Unpowered,
                cardPlay: null,
                fast: true);
        }
    }

    private void ClearTurnSets()
    {
        _freeCopiesThisTurn = null;
        _inspectedKeptTopCards = null;
        _drawnInspectedCardsThisTurn = null;
        _callbacks = null;
    }

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        string prefix = ResolveVariant() switch
        {
            HumeRouteLedgerVariant.EmpiricalBoundary => "HUME_ROUTE_LEDGER.empirical_boundary",
            HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock => "HUME_ROUTE_LEDGER.empirical_boundary_block",
            _ => "HUME_ROUTE_LEDGER.limited_inference",
        };
        try
        {
            if (DynamicVars.TryGetValue(TitleSuffixVarName, out DynamicVar? suffix) && suffix is StringVar sv)
                sv.StringValue = new LocString("relics", $"{prefix}.suffix").GetRawText();
            if (DynamicVars.TryGetValue(EffectBodyVarName, out DynamicVar? body) && body is StringVar bv)
                bv.StringValue = new LocString("relics", $"{prefix}.body").GetRawText();
        }
        catch
        {
            // Headless runtime checks without a loaded LocManager skip UI text sync.
        }
    }
}
