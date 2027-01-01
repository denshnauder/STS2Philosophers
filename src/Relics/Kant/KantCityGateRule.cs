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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

/// <summary>
/// 【城门通则】 (KantCityGateRule):
/// - Weigh (过秤): At the start of each turn, gain 1 Energy. Immune to Weak and Frail.
///   Each turn, when you play a card with the same Energy cost as the previous card played, draw 1 card (up to 2 times per turn).
/// - Urgent (急差): The first time each turn you play an Attack or Skill costing 2 or more Energy,
///   you may discard 1 card from your hand to play that card an extra time.
/// </summary>
public sealed class KantCityGateRule : RelicModel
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
    }

    private const string TitleSuffixVarName = "RuleTitleSuffix";
    private const string EffectBodyVarName = "RuleEffectBody";

    private KantCityGateRuleState _state = new();
    private string _ruleVariantPayload = "weigh";
    private HashSet<CardPlay>? _callbacks;
    private bool _replaying;

    [SavedProperty]
    public string RuleVariantPayload
    {
        get => _ruleVariantPayload;
        set
        {
            AssertMutable();
            _ruleVariantPayload = KantCityGateRuleState.EncodeVariant(KantCityGateRuleState.ParseVariant(value));
            SyncDynamicVars();
        }
    }

    internal KantCityGateRuleVariant ResolveVariant() =>
        KantCityGateRuleState.ParseVariant(_ruleVariantPayload);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        _replaying = false;
        SyncDynamicVars();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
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
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner) return;
        if (ResolveVariant() != KantCityGateRuleVariant.Weigh) return;

        Flash();
        await PlayerCmd.GainEnergy(KantCityGateRuleState.WeighTurnStartEnergy, Owner);
    }

    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower,
        Creature target,
        decimal amount,
        Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (!IsMutable || Owner is null || target != Owner.Creature || amount <= 0m)
            return false;
        if (ResolveVariant() != KantCityGateRuleVariant.Weigh)
            return false;
        if (canonicalPower is WeakPower or FrailPower)
        {
            modifiedAmount = 0m;
            Flash();
            return true;
        }
        return false;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (ResolveVariant() == KantCityGateRuleVariant.Weigh)
        {
            int playedCost = ResolveEffectiveCost(cardPlay);
            if (_state.ObserveWeighCardPlayed(playedCost))
            {
                Flash();
                await CardPileCmd.Draw(choiceContext, 1m, Owner);
            }
            return;
        }

        // Urgent (急差): optional discard 1 hand card to replay first >=2-cost Attack/Skill (non-recursive).
        if (cardPlay.IsAutoPlay || _replaying) return;
        await HandleUrgentAfterCardPlayedAsync(choiceContext, cardPlay);
    }

    internal async Task<bool> HandleUrgentAfterCardPlayedAsync(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        CardModel? preselectedDiscard = null,
        bool skipDiscard = false)
    {
        if (!IsMutable || Owner is null || ResolveVariant() != KantCityGateRuleVariant.Urgent)
            return false;
        if (cardPlay.IsAutoPlay || _replaying) return false;

        bool isAttackOrSkill = cardPlay.Card.Type is CardType.Attack or CardType.Skill;
        int effectiveCost = ResolveEffectiveCost(cardPlay);
        if (!_state.TryClaimUrgentHighCostPlay(isAttackOrSkill, effectiveCost))
            return false;

        var hand = Owner.PlayerCombatState?.Hand.Cards;
        if (hand is null || hand.Count == 0 || skipDiscard)
            return false;

        CardModel? selected;
        if (preselectedDiscard is not null)
        {
            selected = hand.Contains(preselectedDiscard) ? preselectedDiscard : null;
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "KANT_CITY_GATE_RULE.urgent.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).FirstOrDefault();
        }

        if (selected is null) return false;

        Flash();
        await CardCmd.Discard(choiceContext, selected);
        _replaying = true;
        try
        {
            await CardCmd.AutoPlay(choiceContext, cardPlay.Card, cardPlay.Target);
        }
        finally
        {
            _replaying = false;
        }
        return true;
    }

    private static int ResolveEffectiveCost(CardPlay cardPlay) =>
        Math.Max(cardPlay.Resources.EnergySpent, cardPlay.Resources.EnergyValue);

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        string prefix = ResolveVariant() == KantCityGateRuleVariant.Urgent
            ? "KANT_CITY_GATE_RULE.urgent"
            : "KANT_CITY_GATE_RULE.weigh";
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
