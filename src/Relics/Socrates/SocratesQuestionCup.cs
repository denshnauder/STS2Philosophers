using MegaCrit.Sts2.Core.CardSelection;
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
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class SocratesQuestionCup : WesternPracticeRelic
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

    protected override string ProblemId => "KNOWLEDGE_AND_DOUBT";
    protected override string ResourceName => "socrates_question_cup";

    private const string TitleSuffixVarName = "CupTitleSuffix";
    private const string EffectBodyVarName = "CupEffectBody";

    private SocratesQuestionCupState _cupState = new();
    private string _cupVariantPayload = string.Empty;
    private CardModel? _verifyDiscountCard;
    private bool _awaitingVerifyDraw;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string CupVariantPayload
    {
        get => _cupVariantPayload;
        private set
        {
            AssertMutable();
            _cupVariantPayload = SocratesQuestionCupState.EncodeVariant(
                SocratesQuestionCupState.ParseVariant(value));
            SyncCupDynamicVars();
        }
    }

    internal SocratesCupVariant ResolveVariant() =>
        SocratesQuestionCupState.ParseVariant(_cupVariantPayload);

    internal void ConfigureVariant(SocratesCupVariant variant)
    {
        AssertMutable();
        _cupVariantPayload = SocratesQuestionCupState.EncodeVariant(variant);
        SyncCupDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        if (_newtonPractice is not null && NewtonCalibrationPracticeState.TryRestore(_newtonPractice.Encode(), out var copy_newtonPractice))
            _newtonPractice = copy_newtonPractice;
        _cupState = _cupState.CopyForRelic();
        _anselmPractice = _anselmPractice.CopyForRelic();
        if (_newtonCallbacks is not null) _newtonCallbacks = new(_newtonCallbacks, _newtonCallbacks.Comparer);
        SyncCupDynamicVars();
    }

    private void SyncCupDynamicVars()
    {
        if (!IsMutable) return;
        SocratesCupVariant variant = ResolveVariant();
        string suffixKey = variant switch
        {
            SocratesCupVariant.Verify => "SOCRATES_QUESTION_CUP.verify.suffix",
            SocratesCupVariant.Revise => "SOCRATES_QUESTION_CUP.revise.suffix",
            _ => string.Empty,
        };
        string bodyKey = variant switch
        {
            SocratesCupVariant.Verify => "SOCRATES_QUESTION_CUP.verify.body",
            SocratesCupVariant.Revise => "SOCRATES_QUESTION_CUP.revise.body",
            _ => "SOCRATES_QUESTION_CUP.legacy.body",
        };
        try
        {
            if (DynamicVars.TryGetValue(TitleSuffixVarName, out DynamicVar? suffix) && suffix is StringVar sv)
                sv.StringValue = suffixKey.Length > 0 ? new LocString("relics", suffixKey).GetRawText() : string.Empty;
            if (DynamicVars.TryGetValue(EffectBodyVarName, out DynamicVar? body) && body is StringVar bv)
                bv.StringValue = new LocString("relics", bodyKey).GetRawText();
        }
        catch { }
    }

    public override bool ShowCounter => ResolveVariant() == SocratesCupVariant.None && base.ShowCounter;

    private AnselmCombatPracticeState _anselmPractice = new();
    private string? _invalidAnselmPayload;
    private NewtonCalibrationPracticeState? _newtonPractice;
    private string? _invalidNewtonPayload;
    private HashSet<CardPlay>? _newtonCallbacks;

    private NewtonCalibrationPracticeState NewtonPractice => _newtonPractice ??= new();

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string AnselmPracticePayload
    {
        get => _invalidAnselmPayload ?? _anselmPractice.Encode();
        private set
        {
            AssertMutable();
            if (AnselmCombatPracticeState.TryRestore(value, out AnselmCombatPracticeState restored))
            {
                _anselmPractice = restored;
                _invalidAnselmPayload = null;
            }
            else _invalidAnselmPayload = value;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string NewtonPracticePayload
    {
        get => _invalidNewtonPayload
            ?? (_newtonPractice ?? new NewtonCalibrationPracticeState()).Encode();
        private set
        {
            AssertMutable();
            if (NewtonCalibrationPracticeState.TryRestore(value, out NewtonCalibrationPracticeState restored))
            {
                _newtonPractice = restored;
                _invalidNewtonPayload = null;
            }
            else _invalidNewtonPayload = value;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            IEnumerable<IHoverTip> tips = base.ExtraHoverTips;
            if (_invalidAnselmPayload is null
                && TryGetAnselmDisposition(out AnselmProofDisposition disposition))
            {
                string branch = disposition.ToString().ToLowerInvariant();
                tips = tips.Concat([new HoverTip(
                    new LocString("relics", $"SOCRATES_QUESTION_CUP.anselm.{branch}.title"),
                    new LocString("relics", $"SOCRATES_QUESTION_CUP.anselm.{branch}.description"))]);
            }
            if (_invalidNewtonPayload is null && TryGetNewtonSite(out NewtonSite site))
            {
                string branch = site.ToString().ToLowerInvariant();
                tips = tips.Concat([new HoverTip(
                    new LocString("relics", $"SOCRATES_QUESTION_CUP.newton.{branch}.title"),
                    new LocString("relics", $"SOCRATES_QUESTION_CUP.newton.{branch}.description"))]);
            }
            return tips;
        }
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStartLate(choiceContext, player);
        if (player != Owner || _invalidAnselmPayload is not null
            || !TryGetAnselmDisposition(out AnselmProofDisposition disposition)) return;
        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (disposition == AnselmProofDisposition.Withdrawn ? turn != 2 : turn != 1) return;
        RunState run = RunManager.Instance.DebugOnlyGetState()!;
        if (run.CurrentRoom is not CombatRoom room) return;
        string combatKey = $"{run.CurrentActIndex}:{run.ActFloor}:{room.Id}";
        if (!_anselmPractice.TryClaim(combatKey)) return;
        Flash();
        switch (disposition)
        {
            case AnselmProofDisposition.Published:
                await PlayerCmd.GainEnergy(1m, Owner);
                break;
            case AnselmProofDisposition.Revised:
                await CreatureCmd.GainBlock(Owner.Creature, 6, ValueProp.Unpowered,
                    cardPlay: null, fast: true);
                break;
            case AnselmProofDisposition.Withdrawn:
                await CreatureCmd.GainBlock(Owner.Creature, 8, ValueProp.Unpowered,
                    cardPlay: null, fast: true);
                break;
        }
    }

    private bool TryGetAnselmDisposition(out AnselmProofDisposition disposition)
    {
        disposition = AnselmProofDisposition.None;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex != 2 || run.Players.Count != 1
            || !ReferenceEquals(run.Players[0], Owner) || !IsSoleDoctrine
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey
            || shared.PyrrhoReportedCrossing is not { } pyrrho
            || shared.AnselmUnfinishedProof is not { Closed: true } state
            || state.Disposition is not (AnselmProofDisposition.Published
                or AnselmProofDisposition.Revised or AnselmProofDisposition.Withdrawn)
            || !AnselmUnfinishedProofFlow.IsRouteConsistent(state, journey, pyrrho)) return false;
        disposition = state.Disposition;
        return true;
    }

    public override async Task BeforeCombatStart()
    {
        if (ResolveVariant() != SocratesCupVariant.None)
        {
            _cupState.BeginCombat();
            _verifyDiscountCard = null;
            _awaitingVerifyDraw = false;
            return;
        }
        await base.BeforeCombatStart();
        if (_invalidNewtonPayload is not null
            || !TryGetNewtonSite(out _)
            || !TryNewtonCombatKey(out string key)) return;
        if (NewtonPractice.StartCombat(key))
            _newtonCallbacks = null;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (ResolveVariant() != SocratesCupVariant.None)
        {
            _cupState.BeginCombat();
            _verifyDiscountCard = null;
            _awaitingVerifyDraw = false;
            return Task.CompletedTask;
        }
        return base.AfterCombatEnd(room);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext,
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (ResolveVariant() != SocratesCupVariant.None)
        {
            if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
            {
                _cupState.BeginTurn();
                _verifyDiscountCard = null;
                _awaitingVerifyDraw = false;
            }
            return;
        }
        await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
        if (side != CombatSide.Player || !participants.Contains(Owner.Creature)) return;
        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (turn <= 0 || _invalidNewtonPayload is not null
            || !TryGetNewtonSite(out _)
            || !TryNewtonCombatKey(out string key)) return;
        if (NewtonPractice.StartTurn(key, turn))
            _newtonCallbacks = null;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        SocratesCupVariant variant = ResolveVariant();
        if (variant != SocratesCupVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
            if ((Owner.PlayerCombatState?.TurnNumber ?? 0) != 1 || !_cupState.TryClaimTurn1Redraw()) return;
            if (Owner.PlayerCombatState?.Hand.Cards is not { Count: > 0 } hand) return;

            var prefs = new CardSelectorPrefs(
                new LocString("relics", "SOCRATES_QUESTION_CUP.redrawPrompt"), 0, hand.Count);
            List<CardModel> selected = (await CardSelectCmd.FromHand(
                choiceContext, Owner, prefs, _ => true, this)).ToList();
            if (selected.Count == 0) return;

            Flash();
            foreach (CardModel card in selected)
                await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
            _awaitingVerifyDraw = variant == SocratesCupVariant.Verify;
            await CardPileCmd.Draw(choiceContext, selected.Count, Owner);
            _awaitingVerifyDraw = false;
            return;
        }
        await base.AfterPlayerTurnStart(choiceContext, player);
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (ResolveVariant() != SocratesCupVariant.None)
        {
            if (_awaitingVerifyDraw && _verifyDiscountCard is null && Owner is not null
                && card.Owner == Owner && !card.EnergyCost.CostsX)
            {
                _verifyDiscountCard = card;
                _awaitingVerifyDraw = false;
            }
            return Task.CompletedTask;
        }
        return base.AfterCardDrawn(choiceContext, card, fromHandDraw);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        if (ResolveVariant() != SocratesCupVariant.None)
        {
            modifiedCost = cost;
            if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
                || _verifyDiscountCard is null || !ReferenceEquals(card, _verifyDiscountCard))
                return false;
            modifiedCost = Math.Max(0m, cost - SocratesQuestionCupState.VerifyCostReduction);
            return modifiedCost != cost;
        }
        return base.TryModifyEnergyCostInCombat(card, cost, out modifiedCost);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (ResolveVariant() == SocratesCupVariant.Revise)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
            if (!_cupState.TryClaimTurnEnd()) return;
            if (Owner.PlayerCombatState is { } combat
                && combat.DiscardPile.Cards.Count > combat.DrawPile.Cards.Count)
            {
                Flash();
                await PowerCmd.Apply<StretchPower>(
                    choiceContext,
                    Owner.Creature,
                    SocratesQuestionCupState.ReviseStretchReward,
                    Owner.Creature,
                    null);
            }
            return;
        }
        await base.BeforeFlush(choiceContext, player);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (ResolveVariant() != SocratesCupVariant.None) return;
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (!ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay) return;
        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (turn <= 0 || _invalidNewtonPayload is not null
            || !TryGetNewtonSite(out _)
            || !TryNewtonCombatKey(out string key)) return;
        if (!(_newtonCallbacks ??= new HashSet<CardPlay>(ReferenceEqualityComparer.Instance))
            .Add(cardPlay)) return;
        NewtonCalibrationCardKind kind = cardPlay.Card.Type switch
        {
            CardType.Attack => NewtonCalibrationCardKind.Attack,
            CardType.Skill => NewtonCalibrationCardKind.Skill,
            _ => NewtonCalibrationCardKind.Other,
        };
        NewtonPractice.RecordManualCard(key, turn, kind);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext,
        CombatSide side, IEnumerable<Creature> participants)
    {
        await base.AfterSideTurnEnd(choiceContext, side, participants);
        if (side != CombatSide.Player || !participants.Contains(Owner.Creature)) return;
        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        if (turn <= 0 || _invalidNewtonPayload is not null
            || !TryGetNewtonSite(out NewtonSite site)
            || !TryNewtonCombatKey(out string key)) return;
        if (!NewtonPractice.TryClaim(key, turn, site)) return;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, 6, ValueProp.Unpowered,
            cardPlay: null, fast: true);
    }

    private bool TryGetNewtonSite(out NewtonSite site)
    {
        site = NewtonSite.None;
        if (!IsMutable || Owner is null
            || !Owner.Relics.Any(relic => ReferenceEquals(relic, this))) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex != 2 || run.Players.Count != 1
            || !ReferenceEquals(run.Players[0], Owner) || !IsSoleDoctrine
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey
            || shared.SextusOpposedAppearances is not { } sextus
            || shared.DescartesMethodicReconstruction is not { } descartes
            || shared.NewtonTwoSites is not { } state
            || !state.Closed || !state.EdgeCommitted
            || state.Disposition is not (NewtonDisposition.Conditional
                or NewtonDisposition.Rechecked)
            || state.CalibrationSite is not (NewtonSite.Drop or NewtonSite.Tide)
            || !state.IsUsable()
            || !NewtonTwoSitesFlow.IsRouteConsistent(state, journey, sextus, descartes))
            return false;
        site = state.CalibrationSite;
        return true;
    }

    private bool TryNewtonCombatKey(out string key)
    {
        key = string.Empty;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run?.CurrentRoom is not CombatRoom room) return false;
        key = $"{run.CurrentActIndex}:{run.ActFloor}:{room.Id}";
        return true;
    }
}
