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
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

/// <summary>
/// 【货箱签收簿】 (LockeCargoLedger):
/// - WitnessMemory (证人记忆): Draw 2 extra cards at combat start; whenever you shuffle,
///   choose up to 2 cards from your draw pile to add to hand and set their cost to 0 this turn.
/// - ContinuousSignature (连续签字): The first time each turn you play a card of the same type
///   as the last card played on the previous turn, play it an extra time.
/// </summary>
public sealed class LockeCargoLedger : RelicModel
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
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
        if (_freeCardsThisTurn is not null) _freeCardsThisTurn = new(_freeCardsThisTurn, _freeCardsThisTurn.Comparer);
    }

    private const string TitleSuffixVarName = "LedgerTitleSuffix";
    private const string EffectBodyVarName = "LedgerEffectBody";

    private LockeCargoLedgerState _state = new();
    private string _ledgerVariantPayload = "witness_memory";
    private HashSet<CardPlay>? _callbacks;
    private HashSet<CardModel>? _freeCardsThisTurn;
    private bool _replaying;

    [SavedProperty]
    public string LedgerVariantPayload
    {
        get => _ledgerVariantPayload;
        set
        {
            AssertMutable();
            _ledgerVariantPayload = LockeCargoLedgerState.EncodeVariant(
                LockeCargoLedgerState.ParseVariant(value));
            SyncDynamicVars();
        }
    }

    internal LockeCargoLedgerVariant ResolveVariant() =>
        LockeCargoLedgerState.ParseVariant(_ledgerVariantPayload);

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
        _callbacks = null;
        _freeCardsThisTurn = null;
        _replaying = false;
        SyncDynamicVars();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _freeCardsThisTurn = null;
        _replaying = false;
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
            _freeCardsThisTurn = null;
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
            _freeCardsThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (ResolveVariant() != LockeCargoLedgerVariant.WitnessMemory) return;
        if (!_state.TryClaimWitnessOpening()) return;

        Flash();
        await CardPileCmd.Draw(choiceContext, LockeCargoLedgerState.WitnessOpeningDraw, Owner);
    }

    public override async Task AfterShuffle(PlayerChoiceContext choiceContext, Player player)
    {
        await HandleWitnessShuffleAsync(choiceContext, player);
    }

    internal async Task<IReadOnlyList<CardModel>> HandleWitnessShuffleAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        IReadOnlyList<CardModel>? preselectedCards = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() != LockeCargoLedgerVariant.WitnessMemory
            || skipSelection)
        {
            return Array.Empty<CardModel>();
        }
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0)
            return Array.Empty<CardModel>();

        List<CardModel> candidates = combat.DrawPile.Cards.ToList();
        List<CardModel> selected;
        if (preselectedCards is not null)
        {
            selected = preselectedCards
                .Where(c => candidates.Any(d => ReferenceEquals(d, c)))
                .Take(LockeCargoLedgerState.WitnessShuffleMaxSelect)
                .ToList();
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "LOCKE_CARGO_LEDGER.witness_memory.selectionPrompt"),
                0,
                LockeCargoLedgerState.WitnessShuffleMaxSelect);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).ToList();
        }

        if (selected.Count == 0) return Array.Empty<CardModel>();

        Flash();
        _freeCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
        foreach (CardModel card in selected)
        {
            await CardPileCmd.Add(card, PileType.Hand, CardPilePosition.Bottom, this);
            if (!card.EnergyCost.CostsX)
                _freeCardsThisTurn.Add(card);
        }
        return selected;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || ResolveVariant() != LockeCargoLedgerVariant.WitnessMemory
            || _freeCardsThisTurn is null || !_freeCardsThisTurn.Contains(card))
        {
            return false;
        }
        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
        if (ResolveVariant() != LockeCargoLedgerVariant.ContinuousSignature) return;
        if (cardPlay.IsAutoPlay || _replaying) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (!_state.ObserveSignatureCardPlayed((int)cardPlay.Card.Type)) return;

        Flash();
        _replaying = true;
        try
        {
            await CardCmd.AutoPlay(choiceContext, cardPlay.Card, cardPlay.Target);
        }
        finally
        {
            _replaying = false;
        }
    }

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        string prefix = ResolveVariant() == LockeCargoLedgerVariant.ContinuousSignature
            ? "LOCKE_CARGO_LEDGER.continuous_signature"
            : "LOCKE_CARGO_LEDGER.witness_memory";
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
