using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

public sealed class AristotleCategoryTablet : WesternPracticeRelic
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
        if (_baconComparison is not null && BaconCombatComparisonState.TryRestore(_baconComparison.Encode(), out var copy_baconComparison))
            _baconComparison = copy_baconComparison;
        _tabletState = _tabletState.CopyForRelic();
        if (_tabletCallbacks is not null) _tabletCallbacks = new(_tabletCallbacks, _tabletCallbacks.Comparer);
        if (_baconCallbacks is not null) _baconCallbacks = new(_baconCallbacks, _baconCallbacks.Comparer);
    }

    protected override string ProblemId => "LANGUAGE_AND_MEANING";
    protected override string ResourceName => "aristotle_category_tablet";

    private const string TitleSuffixVarName = "TabletTitleSuffix";
    private const string EffectBodyVarName = "TabletEffectBody";

    private AristotleCategoryTabletState _tabletState = new();
    private string _tabletVariantPayload = string.Empty;
    private HashSet<CardPlay>? _tabletCallbacks;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string TabletVariantPayload
    {
        get => _tabletVariantPayload;
        private set
        {
            AssertMutable();
            _tabletVariantPayload = AristotleCategoryTabletState.EncodeVariant(
                AristotleCategoryTabletState.ParseVariant(value));
            SyncTabletDynamicVars();
        }
    }

    internal AristotleTabletVariant ResolveVariant() =>
        AristotleCategoryTabletState.ParseVariant(_tabletVariantPayload);

    internal void ConfigureVariant(AristotleTabletVariant variant)
    {
        AssertMutable();
        _tabletVariantPayload = AristotleCategoryTabletState.EncodeVariant(variant);
        SyncTabletDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    private void SyncTabletDynamicVars()
    {
        if (!IsMutable) return;
        AristotleTabletVariant variant = ResolveVariant();
        string suffixKey = variant switch
        {
            AristotleTabletVariant.Reference => "ARISTOTLE_CATEGORY_TABLET.reference.suffix",
            AristotleTabletVariant.Diagram => "ARISTOTLE_CATEGORY_TABLET.diagram.suffix",
            AristotleTabletVariant.Contrast => "ARISTOTLE_CATEGORY_TABLET.contrast.suffix",
            _ => string.Empty,
        };
        string bodyKey = variant switch
        {
            AristotleTabletVariant.Reference => "ARISTOTLE_CATEGORY_TABLET.reference.body",
            AristotleTabletVariant.Diagram => "ARISTOTLE_CATEGORY_TABLET.diagram.body",
            AristotleTabletVariant.Contrast => "ARISTOTLE_CATEGORY_TABLET.contrast.body",
            _ => "ARISTOTLE_CATEGORY_TABLET.legacy.body",
        };
        try
        {
            if (DynamicVars.TryGetValue(TitleSuffixVarName, out DynamicVar? suffix) && suffix is StringVar sv)
                sv.StringValue = suffixKey.Length > 0 ? new LocString("relics", suffixKey).GetRawText() : string.Empty;
            if (DynamicVars.TryGetValue(EffectBodyVarName, out DynamicVar? body) && body is StringVar bv)
                bv.StringValue = new LocString("relics", bodyKey).GetRawText();
        }
        catch
        {
            // Headless runtime checks without a loaded LocManager skip UI text sync.
        }
    }

    internal bool CanOfferOckham => IsMutable && Owner is not null && IsSoleDoctrine;
    internal bool CanOfferBacon => CanOfferOckham;
    private BaconCombatComparisonState? _baconComparison;
    private string? _invalidBaconPayload;
    private HashSet<CardPlay>? _baconCallbacks;
    private BaconCombatComparisonState Comparison => _baconComparison ??= BaconCombatComparisonState.Create();
    protected override bool UseCategoryDiscount => ResolveVariant() == AristotleTabletVariant.None && !TryGetBaconDisposition(out _);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string BaconComparisonPayload
    {
        get => _invalidBaconPayload ?? _baconComparison?.Encode() ?? string.Empty;
        private set
        {
            AssertMutable();
            if (BaconCombatComparisonState.TryRestore(value, out BaconCombatComparisonState restored))
            {
                _baconComparison = restored;
                _invalidBaconPayload = null;
            }
            else _invalidBaconPayload = value;
        }
    }

    protected override bool UseNamedCategory
    {
        get
        {
            if (!CanOfferOckham) return false;
            RunManager manager = RunManager.Instance;
            RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
            if (run is null || run.Players.Count != 1 || !ReferenceEquals(run.Players[0], Owner)
                || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
                || shared?.WesternJourney is not { } journey || shared.GorgiasSpeechInquiry is not { } gorgias
                || shared.OckhamNamesInquiry is not { Closed: true, Disposition: OckhamNamesDisposition.Named } state)
                return false;
            if (shared.BaconSampleLedger is { Closed: true, FixedSlotResolved: true, EdgeCommitted: false } bacon
                && BaconSampleLedgerFlow.IsRouteConsistent(bacon, journey, state, gorgias))
                journey = BaconSampleLedgerFlow.OckhamHistoryJourney(journey);
            return OckhamNamesInquiryFlow.IsRouteConsistent(state, journey, gorgias);
        }
    }

    public override int DisplayAmount
    {
        get
        {
            if (!TryGetBaconDisposition(out BaconReportDisposition disposition)) return base.DisplayAmount;
            if (_invalidBaconPayload is not null || !TryCombatKey(out string key)) return 0;
            return Comparison.Counter(key, disposition == BaconReportDisposition.Limited ? 1 : 2,
                Owner.PlayerCombatState?.TurnNumber ?? 0);
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (TryGetBaconDisposition(out BaconReportDisposition disposition))
            {
                string branch = _invalidBaconPayload is not null ? "unavailable"
                    : disposition == BaconReportDisposition.Limited ? "limited" : "control";
                return [new HoverTip(new LocString("relics", $"ARISTOTLE_CATEGORY_TABLET.bacon.{branch}.title"),
                    new LocString("relics", $"ARISTOTLE_CATEGORY_TABLET.bacon.{branch}.description"))];
            }
            return UseNamedCategory ? base.ExtraHoverTips.Concat([new HoverTip(
                new LocString("relics", "ARISTOTLE_CATEGORY_TABLET.ockham.title"),
                new LocString("relics", "ARISTOTLE_CATEGORY_TABLET.ockham.description"))]) : base.ExtraHoverTips;
        }
    }

    public override Task BeforeCombatStart()
    {
        _tabletState.BeginCombat();
        _tabletCallbacks = null;
        return base.BeforeCombatStart();
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _tabletState.BeginCombat();
        _tabletCallbacks = null;
        return base.AfterCombatEnd(room);
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _tabletState.BeginTurn();
            _tabletCallbacks = null;
        }
        return base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsMutable && Owner is not null && ReferenceEquals(player, Owner)
            && ResolveVariant() == AristotleTabletVariant.Diagram
            && Owner.PlayerCombatState is { } combat
            && _tabletState.TryClaimDiagramOpening())
        {
            CardModel? atk = combat.DrawPile.Cards.FirstOrDefault(c => c.Type == CardType.Attack);
            CardModel? skl = combat.DrawPile.Cards.FirstOrDefault(c => c.Type == CardType.Skill);
            if (skl is not null)
            {
                combat.DrawPile.RemoveInternal(skl, silent: true);
                combat.DrawPile.AddInternal(skl, 0, silent: true);
            }
            if (atk is not null)
            {
                combat.DrawPile.RemoveInternal(atk, silent: true);
                combat.DrawPile.AddInternal(atk, 0, silent: true);
            }
            if (atk is not null || skl is not null)
                Flash();
        }
        return base.BeforeHandDraw(player, choiceContext, combatState);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner))
            return;
        if (ResolveVariant() == AristotleTabletVariant.Contrast && _tabletState.TryClaimContrastNextTurnReward())
        {
            Flash();
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                AristotleCategoryTabletState.ContrastVigorAmount,
                Owner.Creature,
                null);
            await PowerCmd.Apply<StretchPower>(
                choiceContext,
                Owner.Creature,
                AristotleCategoryTabletState.ContrastStretchAmount,
                Owner.Creature,
                null);
        }
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (IsMutable && side == CombatSide.Player && Owner is not null
            && participants.Contains(Owner.Creature)
            && ResolveVariant() == AristotleTabletVariant.Contrast)
        {
            if (_tabletState.EvaluateContrastEndTurn())
                Flash();
        }
        return base.AfterSideTurnEnd(choiceContext, side, participants);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        AristotleTabletVariant variant = ResolveVariant();
        if (variant != AristotleTabletVariant.None)
        {
            modifiedCost = cost;
            if (!IsMutable || Owner is null || card.Owner != Owner || variant != AristotleTabletVariant.Reference)
                return false;
            bool eligibleType = card.Type is CardType.Attack or CardType.Skill or CardType.Power;
            if (!_tabletState.CanDiscountReference(eligibleType, card.EnergyCost.CostsX, (int)cost))
                return false;
            modifiedCost = Math.Max(0m, cost - 1m);
            return modifiedCost != cost;
        }
        return base.TryModifyEnergyCostInCombat(card, cost, out modifiedCost);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay play)
    {
        AristotleTabletVariant variant = ResolveVariant();
        if (variant != AristotleTabletVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(play.Player, Owner)) return;
            _tabletCallbacks ??= new(ReferenceEqualityComparer.Instance);
            if (!_tabletCallbacks.Add(play)) return;

            switch (variant)
            {
                case AristotleTabletVariant.Reference:
                {
                    bool eligibleType = play.Card.Type is CardType.Attack or CardType.Skill or CardType.Power;
                    int preDiscountCost = play.Card.EnergyCost.GetWithModifiers(CostModifiers.None);
                    // Use current effective cost (before this relic's -1 if already locked on tier 1/2+)
                    int currentEffective = _tabletState.LockedTierThisTurn == AristotleCostTier.None
                        ? Math.Max(0, play.Resources.EnergySpent)
                        : Math.Max(0, play.Resources.EnergySpent + (_tabletState.LockedTierThisTurn is AristotleCostTier.One or AristotleCostTier.TwoPlus && _tabletState.RemainingTierCharges > 0 && AristotleCategoryTabletState.ClassifyCost(preDiscountCost) == _tabletState.LockedTierThisTurn ? 1 : 0));
                    AristotleReferencePlayOutcome outcome = _tabletState.ObserveReferenceCardPlayed(
                        !play.IsAutoPlay,
                        eligibleType,
                        play.Card.EnergyCost.CostsX,
                        currentEffective);
                    if (outcome == AristotleReferencePlayOutcome.ZeroTierDrawAndStretch)
                    {
                        Flash();
                        await CardPileCmd.Draw(choiceContext, AristotleCategoryTabletState.ReferenceZeroTierDraw, Owner);
                        await PowerCmd.Apply<StretchPower>(
                            choiceContext,
                            Owner.Creature,
                            AristotleCategoryTabletState.ReferenceZeroTierStretch,
                            Owner.Creature,
                            null);
                    }
                    else if (outcome is AristotleReferencePlayOutcome.LockedTier or AristotleReferencePlayOutcome.DiscountConsumed)
                    {
                        Flash();
                    }
                    return;
                }
                case AristotleTabletVariant.Diagram:
                {
                    if (_tabletState.ObserveDiagramCardPlayed(
                        play.Card.Type == CardType.Attack,
                        play.Card.Type == CardType.Skill))
                    {
                        Flash();
                        await PowerCmd.Apply<PlatingPower>(
                            choiceContext,
                            Owner.Creature,
                            AristotleCategoryTabletState.DiagramPlatingAmount,
                            Owner.Creature,
                            null);
                    }
                    return;
                }
                case AristotleTabletVariant.Contrast:
                {
                    _tabletState.ObserveContrastCardPlayed(
                        play.Card.Type == CardType.Attack,
                        play.Card.Type == CardType.Skill);
                    return;
                }
            }
        }

        await base.AfterCardPlayed(choiceContext, play);
        if (play.Player != Owner || play.IsAutoPlay || _invalidBaconPayload is not null
            || !TryGetBaconDisposition(out BaconReportDisposition disposition)
            || !TryCombatKey(out string key) || Owner.PlayerCombatState is not { } combat) return;
        int targetTurn = disposition == BaconReportDisposition.Limited ? 1 : 2;
        if (combat.TurnNumber != targetTurn || Comparison.Counter(key, targetTurn, combat.TurnNumber) == 0) return;
        _baconCallbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_baconCallbacks.Add(play)) return;
        BaconComparisonKind kind = play.Card.Type switch
        {
            CardType.Attack => BaconComparisonKind.Attack,
            CardType.Skill => BaconComparisonKind.Skill,
            CardType.Power => BaconComparisonKind.Power,
            _ => BaconComparisonKind.Other,
        };
        bool draw = Comparison.ObserveManual(key, targetTurn, combat.TurnNumber, kind);
        InvokeDisplayAmountChanged();
        if (!draw) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, disposition == BaconReportDisposition.Limited ? 2m : 3m, Owner);
    }

    private bool TryGetBaconDisposition(out BaconReportDisposition disposition)
    {
        disposition = BaconReportDisposition.None;
        if (!CanOfferBacon) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex != 2 || run.Players.Count != 1
            || !ReferenceEquals(run.Players[0], Owner)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey || shared.OckhamNamesInquiry is not { } ockham
            || shared.GorgiasSpeechInquiry is not { } gorgias
            || shared.BaconSampleLedger is not { Closed: true, EdgeCommitted: true } state
            || !BaconSampleLedgerFlow.IsRouteConsistent(state, journey, ockham, gorgias)
            || state.Disposition is not (BaconReportDisposition.Limited or BaconReportDisposition.Control)) return false;
        disposition = state.Disposition;
        return true;
    }

    private static bool TryCombatKey(out string key)
    {
        key = string.Empty;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run?.CurrentRoom is not CombatRoom { Id: int id }) return false;
        key = $"{run.CurrentActIndex}:{run.ActFloor}:{id}";
        return true;
    }
}
