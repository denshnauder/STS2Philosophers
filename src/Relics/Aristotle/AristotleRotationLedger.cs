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
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class AristotleRotationLedger : RelicModel
{
    private const string RotationVarName = "Rotation";
    private const string SoleSealPayloadValue = "sole_seal";
    private const string RotationPayloadValue = "rotation";

    private string _ledgerVariantPayload = string.Empty;
    private AristotleRotationLedgerState _state;
    private string? _invalidCombatPayload;
    private HashSet<CardPlay>? _callbacks;

    public override RelicRarity Rarity => RelicRarity.None;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BoolVar(RotationVarName, false)];

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string LedgerVariantPayload
    {
        get => _ledgerVariantPayload;
        private set
        {
            AssertMutable();
            _ledgerVariantPayload = value ?? string.Empty;
            SyncDynamicVars();
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string LedgerCombatPayload
    {
        get => _invalidCombatPayload ?? _state.Encode();
        private set
        {
            AssertMutable();
            if (_invalidCombatPayload is not null) return;
            if (AristotleRotationLedgerState.TryRestore(value, out var restored)) _state = restored;
            else _invalidCombatPayload = value;
        }
    }

    internal void ConfigureVariant(AristotleLedgerVariant variant)
    {
        LedgerVariantPayload = variant == AristotleLedgerVariant.Rotation
            ? RotationPayloadValue
            : SoleSealPayloadValue;
    }

    public AristotleLedgerVariant ResolveVariant() =>
        string.Equals(_ledgerVariantPayload, RotationPayloadValue, StringComparison.OrdinalIgnoreCase)
            ? AristotleLedgerVariant.Rotation
            : AristotleLedgerVariant.SoleSeal;

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        if (DynamicVars.TryGetValue(RotationVarName, out DynamicVar? var) && var is BoolVar boolVar)
            boolVar.BoolVal = ResolveVariant() == AristotleLedgerVariant.Rotation;
    }

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
        SyncDynamicVars();
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        SyncDynamicVars();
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
        if (!IsMutable || player != Owner || _invalidCombatPayload is not null) return;
        if (ResolveVariant() != AristotleLedgerVariant.Rotation) return;
        if (!_state.TryClaimBonusDrawNextTurn()) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!IsMutable || Owner is null || _invalidCombatPayload is not null) return 0m;
        if (ResolveVariant() != AristotleLedgerVariant.SoleSeal) return 0m;
        if (dealer != Owner.Creature || cardSource is not { Type: CardType.Attack } || cardSource.Owner != Owner)
            return 0m;
        return _state.CurrentFirstAttackBonusDamage();
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner || _invalidCombatPayload is not null)
            return Task.CompletedTask;
        if (ResolveVariant() != AristotleLedgerVariant.SoleSeal)
            return Task.CompletedTask;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return Task.CompletedTask;

        if (_state.ObservePlayedCard(cardPlay.Card.Type))
            Flash();
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner || _invalidCombatPayload is not null) return;
        if (ResolveVariant() != AristotleLedgerVariant.Rotation) return;
        if (Owner.PlayerCombatState is not { } combat || combat.Hand.Cards.Count == 0) return;

        var prefs = new CardSelectorPrefs(
            new LocString("relics", "ARISTOTLE_ROTATION_LEDGER.selectionPrompt"), 0, 1);
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).FirstOrDefault();
        if (selected is null) return;

        await ApplyRotationPlacementAsync(selected);
    }

    internal async Task ApplyRotationPlacementAsync(CardModel selected)
    {
        if (!IsMutable || Owner is null || _invalidCombatPayload is not null) return;
        if (ResolveVariant() != AristotleLedgerVariant.Rotation) return;

        await CardPileCmd.Add(selected, PileType.Draw, CardPilePosition.Top, this);
        bool triggered = _state.ObserveRotationPlacement(selected.Type, out bool shouldUpgradePermanently);
        if (triggered)
            Flash();
        if (shouldUpgradePermanently)
        {
            if (selected.IsUpgradable)
                CardCmd.Upgrade(selected);
            if (selected.DeckVersion is { IsUpgradable: true } deckCard)
                CardCmd.Upgrade(deckCard);
        }
    }
}
