using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class SmithSpectatorLedger : RelicModel
{
    private const string ExchangeVarName = "Exchange";
    private const string SympathyPayloadValue = "sympathy";
    private const string ExchangePayloadValue = "exchange";

    private string _ledgerVariantPayload = string.Empty;
    private SmithSpectatorLedgerState _state;
    private bool _mirroringDebuff;

    public override RelicRarity Rarity => RelicRarity.None;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BoolVar(ExchangeVarName, false)];

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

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
    public int LastExchangeTurn
    {
        get => _state.LastExchangeTurn;
        private set
        {
            AssertMutable();
            _state.RestoreLastExchangeTurn(value);
        }
    }

    internal void ConfigureVariant(SmithLedgerVariant variant)
    {
        LedgerVariantPayload = variant == SmithLedgerVariant.Exchange
            ? ExchangePayloadValue
            : SympathyPayloadValue;
    }

    public SmithLedgerVariant ResolveVariant() =>
        string.Equals(_ledgerVariantPayload, ExchangePayloadValue, StringComparison.Ordinal)
            ? SmithLedgerVariant.Exchange
            : SmithLedgerVariant.Sympathy;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        SyncDynamicVars();
    }

    private void SyncDynamicVars()
    {
        if (DynamicVars.ContainsKey(ExchangeVarName) && DynamicVars[ExchangeVarName] is BoolVar exchangeVar)
            exchangeVar.BoolVal = ResolveVariant() == SmithLedgerVariant.Exchange;
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _mirroringDebuff = false;
        SyncDynamicVars();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature))
            _state.ClearTurnDiscount();
        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (ResolveVariant() != SmithLedgerVariant.Sympathy || amount <= 0m)
            return;

        // 1) Whenever you receive a debuff applied by an enemy, all living enemies receive the same stacks.
        if (!_mirroringDebuff
            && power.Owner == Owner.Creature
            && power.Type == PowerType.Debuff
            && applier is { Side: CombatSide.Enemy }
            && Owner.Creature.CombatState is { } combat)
        {
            _mirroringDebuff = true;
            try
            {
                Flash();
                foreach (Creature enemy in combat.Enemies.Where(e => e.IsAlive).ToArray())
                {
                    PowerModel mirrored = ModelDb.GetById<PowerModel>(power.Id).ToMutable();
                    await PowerCmd.Apply(
                        choiceContext,
                        mirrored,
                        enemy,
                        amount,
                        Owner.Creature,
                        null);
                }
            }
            finally
            {
                _mirroringDebuff = false;
            }
            return;
        }

        // 2) Whenever you apply Weak or Vulnerable to an enemy, gain 6 Block and draw 1 card.
        if (!_mirroringDebuff
            && power is (WeakPower or VulnerablePower)
            && power.Owner is { Side: CombatSide.Enemy }
            && applier == Owner.Creature)
        {
            Flash();
            await CreatureCmd.GainBlock(
                Owner.Creature,
                SmithSpectatorLedgerState.SympathyBlockReward,
                ValueProp.Unpowered,
                null,
                fast: true);
            await CardPileCmd.Draw(
                choiceContext,
                SmithSpectatorLedgerState.SympathyDrawReward,
                Owner);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (ResolveVariant() != SmithLedgerVariant.Exchange
            || cardPlay.Player != Owner
            || Owner.PlayerCombatState is not { } combat
            || !_state.CanTriggerExchange(combat.TurnNumber)
            || cardPlay.Card.EnergyCost.CostsX)
            return;

        int canonicalCost = cardPlay.Card.EnergyCost.Canonical;
        if (canonicalCost < 1)
            return;

        List<CardModel> candidates = combat.DiscardPile.Cards
            .Where(card => !ReferenceEquals(card, cardPlay.Card)
                && !card.EnergyCost.CostsX
                && card.EnergyCost.Canonical == canonicalCost)
            .ToList();
        if (candidates.Count == 0)
            return;

        if (!_state.TryTriggerExchange(combat.TurnNumber))
            return;

        CardModel? chosen;
        if (candidates.Count == 1)
        {
            chosen = candidates[0];
        }
        else
        {
            CardModel[] selected = (await CardSelectCmd.FromSimpleGrid(
                choiceContext,
                candidates,
                Owner,
                new CardSelectorPrefs(
                    new LocString("relics", "SMITH_SPECTATOR_LEDGER.selectPrompt"),
                    1))).ToArray();
            chosen = selected.FirstOrDefault();
        }

        if (chosen is null || chosen.Pile?.Type != PileType.Discard)
            return;

        Flash();
        await CardPileCmd.Add(chosen, PileType.Hand, CardPilePosition.Bottom, this);
        _state.SetZeroCostCard(combat.TurnNumber, chosen);
    }

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal cost,
        out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (card.Owner != Owner
            || card.EnergyCost.CostsX
            || ResolveVariant() != SmithLedgerVariant.Exchange
            || Owner.PlayerCombatState is not { } combat
            || !_state.IsZeroCostForTurn(combat.TurnNumber, card))
            return false;

        modifiedCost = 0m;
        return modifiedCost != cost;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature))
            _state.ClearTurnDiscount();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
        _mirroringDebuff = false;
        return Task.CompletedTask;
    }
}
