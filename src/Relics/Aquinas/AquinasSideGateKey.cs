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
/// 【侧门铜钥】 (AquinasSideGateKey):
/// - PublicRevision (公开修订): The first time each turn you play a Skill, gain 1 Energy and draw 1 card;
///   if that Skill has Exhaust, instead shuffle an upgraded copy of it into your draw pile.
/// - OneTimeException (仅此一次): At the start of each combat, gain 1 Energy and draw 2 extra cards.
///   The first time each turn you play an Attack, you may choose 1 card from your discard or exhaust pile
///   to add to your hand, reducing its cost by 1 this turn (up to 3 times per combat).
/// </summary>
public sealed class AquinasSideGateKey : RelicModel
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
        if (_discountedCardsThisTurn is not null) _discountedCardsThisTurn = new(_discountedCardsThisTurn, _discountedCardsThisTurn.Comparer);
    }

    private const string TitleSuffixVarName = "KeyTitleSuffix";
    private const string EffectBodyVarName = "KeyEffectBody";

    private AquinasSideGateKeyState _state = new();
    private string _keyVariantPayload = "public_revision";
    private HashSet<CardPlay>? _callbacks;
    private HashSet<CardModel>? _discountedCardsThisTurn;

    [SavedProperty]
    public string KeyVariantPayload
    {
        get => _keyVariantPayload;
        set
        {
            AssertMutable();
            _keyVariantPayload = AquinasSideGateKeyState.EncodeVariant(AquinasSideGateKeyState.ParseVariant(value));
            SyncDynamicVars();
        }
    }

    internal AquinasSideGateKeyVariant ResolveVariant() =>
        AquinasSideGateKeyState.ParseVariant(_keyVariantPayload);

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
        _discountedCardsThisTurn = null;
        SyncDynamicVars();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        _discountedCardsThisTurn = null;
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
            _discountedCardsThisTurn = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || player != Owner) return;
        if (ResolveVariant() != AquinasSideGateKeyVariant.OneTimeException) return;
        if (!_state.TryClaimOneTimeOpening()) return;

        Flash();
        await PlayerCmd.GainEnergy(AquinasSideGateKeyState.OneTimeOpeningEnergy, Owner);
        await CardPileCmd.Draw(choiceContext, AquinasSideGateKeyState.OneTimeOpeningDraw, Owner);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
            || ResolveVariant() != AquinasSideGateKeyVariant.OneTimeException
            || _discountedCardsThisTurn is null || !_discountedCardsThisTurn.Contains(card))
            return false;
        modifiedCost = Math.Max(0m, cost - AquinasSideGateKeyState.OneTimeCostReduction);
        return modifiedCost != cost;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || cardPlay.Player != Owner) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (ResolveVariant() == AquinasSideGateKeyVariant.PublicRevision)
        {
            if (!_state.TryClaimFirstSkillThisTurn(cardPlay.Card.Type == CardType.Skill)) return;

            Flash();
            if (cardPlay.Card.Keywords.Contains(CardKeyword.Exhaust))
            {
                if (Owner.Creature.CombatState is CombatState combatState)
                {
                    CardModel canonical = ModelDb.GetById<CardModel>(cardPlay.Card.Id);
                    CardModel copy = combatState.CreateCard(canonical, Owner);
                    if (copy.IsUpgradable)
                        CardCmd.Upgrade(copy);
                    await CardPileCmd.Add(copy, PileType.Draw, CardPilePosition.Random, this);
                }
            }
            else
            {
                await PlayerCmd.GainEnergy(AquinasSideGateKeyState.PublicSkillEnergy, Owner);
                await CardPileCmd.Draw(choiceContext, AquinasSideGateKeyState.PublicSkillDraw, Owner);
            }
            return;
        }

        await HandleOneTimeFirstAttackAsync(choiceContext, cardPlay);
    }

    internal async Task<bool> HandleOneTimeFirstAttackAsync(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        CardModel? preselectedCard = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || ResolveVariant() != AquinasSideGateKeyVariant.OneTimeException)
            return false;
        if (!_state.TryClaimFirstAttackForRetrieve(cardPlay.Card.Type == CardType.Attack))
            return false;

        if (Owner.PlayerCombatState is not { } combat || skipSelection)
            return false;

        List<CardModel> candidates = [];
        candidates.AddRange(combat.DiscardPile.Cards);
        candidates.AddRange(combat.ExhaustPile.Cards);
        if (candidates.Count == 0) return false;

        CardModel? selected;
        if (preselectedCard is not null)
        {
            selected = candidates.Contains(preselectedCard) ? preselectedCard : null;
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "AQUINAS_SIDE_GATE_KEY.one_time.selectionPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null || !_state.TryRecordRetrieve()) return false;

        Flash();
        await CardPileCmd.Add(selected, PileType.Hand, CardPilePosition.Bottom, this);
        _discountedCardsThisTurn ??= new(ReferenceEqualityComparer.Instance);
        _discountedCardsThisTurn.Add(selected);
        return true;
    }

    private void SyncDynamicVars()
    {
        if (!IsMutable) return;
        string prefix = ResolveVariant() == AquinasSideGateKeyVariant.OneTimeException
            ? "AQUINAS_SIDE_GATE_KEY.one_time"
            : "AQUINAS_SIDE_GATE_KEY.public_revision";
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
