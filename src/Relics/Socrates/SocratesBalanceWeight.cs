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

public sealed class SocratesBalanceWeight : WesternPracticeRelic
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

    protected override string ProblemId => "VIRTUE_AND_HAPPINESS";
    protected override string ResourceName => "socrates_balance_weight";

    private const string TitleSuffixVarName = "WeightTitleSuffix";
    private const string EffectBodyVarName = "WeightEffectBody";

    private SocratesBalanceWeightState _weightState = new();
    private string _weightVariantPayload = string.Empty;
    private HashSet<CardModel>? _markedCards;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string WeightVariantPayload
    {
        get => _weightVariantPayload;
        private set
        {
            AssertMutable();
            _weightVariantPayload = SocratesBalanceWeightState.EncodeVariant(
                SocratesBalanceWeightState.ParseVariant(value));
            SyncWeightDynamicVars();
        }
    }

    internal SocratesWeightVariant ResolveVariant() =>
        SocratesBalanceWeightState.ParseVariant(_weightVariantPayload);

    internal void ConfigureVariant(SocratesWeightVariant variant)
    {
        AssertMutable();
        _weightVariantPayload = SocratesBalanceWeightState.EncodeVariant(variant);
        SyncWeightDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _weightState = _weightState.CopyForRelic();
        _plotinusPractice = _plotinusPractice.CopyForRelic();
        if (_markedCards is not null) _markedCards = new(_markedCards, _markedCards.Comparer);
        if (_plotinusCallbacks is not null) _plotinusCallbacks = new(_plotinusCallbacks, _plotinusCallbacks.Comparer);
        SyncWeightDynamicVars();
    }

    private void SyncWeightDynamicVars()
    {
        if (!IsMutable) return;
        SocratesWeightVariant variant = ResolveVariant();
        string suffixKey = variant switch
        {
            SocratesWeightVariant.Motive => "SOCRATES_BALANCE_WEIGHT.motive.suffix",
            SocratesWeightVariant.Commit => "SOCRATES_BALANCE_WEIGHT.commit.suffix",
            SocratesWeightVariant.Weigh => "SOCRATES_BALANCE_WEIGHT.weigh.suffix",
            _ => string.Empty,
        };
        string bodyKey = variant switch
        {
            SocratesWeightVariant.Motive => "SOCRATES_BALANCE_WEIGHT.motive.body",
            SocratesWeightVariant.Commit => "SOCRATES_BALANCE_WEIGHT.commit.body",
            SocratesWeightVariant.Weigh => "SOCRATES_BALANCE_WEIGHT.weigh.body",
            _ => "SOCRATES_BALANCE_WEIGHT.legacy.body",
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

    public override bool ShowCounter => ResolveVariant() == SocratesWeightVariant.None && base.ShowCounter;

    private PlotinusCombatPracticeState _plotinusPractice = new();
    private string? _invalidPlotinusPayload;
    private HashSet<object>? _plotinusCallbacks;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string PlotinusPracticePayload
    {
        get => _invalidPlotinusPayload ?? _plotinusPractice.Encode();
        private set
        {
            AssertMutable();
            if (PlotinusCombatPracticeState.TryRestore(value, out PlotinusCombatPracticeState restored))
            {
                _plotinusPractice = restored;
                _invalidPlotinusPayload = null;
            }
            else _invalidPlotinusPayload = value;
            _plotinusCallbacks = null;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        IsPlotinusRoute() && _invalidPlotinusPayload is null
            ? base.ExtraHoverTips.Concat([new HoverTip(
                new LocString("relics", "SOCRATES_BALANCE_WEIGHT.plotinus.title"),
                new LocString("relics", "SOCRATES_BALANCE_WEIGHT.plotinus.description"))])
            : base.ExtraHoverTips;

    public override async Task BeforeCombatStart()
    {
        if (ResolveVariant() != SocratesWeightVariant.None)
        {
            _weightState.BeginCombat();
            _markedCards = null;
            return;
        }
        await base.BeforeCombatStart();
        if (_invalidPlotinusPayload is null) _plotinusPractice.BeginCombat();
        _plotinusCallbacks = null;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext,
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (ResolveVariant() != SocratesWeightVariant.None)
        {
            if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
                _weightState.BeginTurn();
            return;
        }
        await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
        if (_invalidPlotinusPayload is null && side == CombatSide.Player
            && participants.Contains(Owner.Creature)
            && Owner.PlayerCombatState is { } playerCombatState
            && _plotinusPractice.BeginTurn(playerCombatState.TurnNumber))
            _plotinusCallbacks = null;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ResolveVariant() != SocratesWeightVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
            if (!_weightState.TryClaimTurnStart()) return;
            List<CardModel>? eligible = Owner.PlayerCombatState?.Hand.Cards
                .Where(c => c.Type is CardType.Attack or CardType.Skill)
                .ToList();
            if (eligible is null || eligible.Count == 0) return;

            var prefs = new CardSelectorPrefs(
                new LocString("relics", "SOCRATES_BALANCE_WEIGHT.selectPrompt"), 1);
            CardModel? picked = eligible.Count == 1
                ? eligible[0]
                : (await CardSelectCmd.FromHand(choiceContext, Owner, prefs,
                    c => c.Type is CardType.Attack or CardType.Skill, this)).FirstOrDefault();
            if (picked is null) return;

            Flash();
            CardCmd.ApplyKeyword(picked, CardKeyword.Retain);
            CardCmd.ApplyKeyword(picked, CardKeyword.Exhaust);
            _markedCards ??= new(ReferenceEqualityComparer.Instance);
            _markedCards.Add(picked);
            return;
        }
        await base.AfterPlayerTurnStart(choiceContext, player);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        if (ResolveVariant() != SocratesWeightVariant.None)
        {
            modifiedCost = cost;
            if (!IsMutable || Owner is null || card.Owner != Owner || card.EnergyCost.CostsX
                || _markedCards is null || !_markedCards.Contains(card))
                return false;
            modifiedCost = Math.Max(0m, cost - SocratesBalanceWeightState.CostReduction);
            return modifiedCost != cost;
        }
        return base.TryModifyEnergyCostInCombat(card, cost, out modifiedCost);
    }

    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (ResolveVariant() != SocratesWeightVariant.None) return cardLocation;
        return base.ModifyCardPlayResultLocation(card, isAutoPlay, resources, cardLocation);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        SocratesWeightVariant variant = ResolveVariant();
        if (variant == SocratesWeightVariant.None)
        {
            await base.AfterCardExhausted(choiceContext, card, causedByEthereal);
            return;
        }
        if (!IsMutable || Owner is null || card.Owner != Owner) return;

        if (variant == SocratesWeightVariant.Motive && _markedCards is not null && _markedCards.Remove(card))
        {
            Flash();
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                Owner.Creature,
                SocratesBalanceWeightState.MotiveVigorReward,
                Owner.Creature,
                null);
        }
        else if (variant == SocratesWeightVariant.Weigh && _weightState.ObserveExhaust())
        {
            Flash();
            await CreatureCmd.Heal(Owner.Creature, SocratesBalanceWeightState.WeighHealAmount);
        }
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (ResolveVariant() == SocratesWeightVariant.Commit)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
            if (!_weightState.TryClaimTurnEnd()) return;
            int retainedCount = Owner.PlayerCombatState?.Hand.Cards
                .Count(c => c.ShouldRetainThisTurn || c.Keywords.Contains(CardKeyword.Retain)) ?? 0;
            if (retainedCount > 0)
            {
                Flash();
                await PowerCmd.Apply<PlatingPower>(
                    choiceContext,
                    Owner.Creature,
                    retainedCount * SocratesBalanceWeightState.CommitPlatingPerRetained,
                    Owner.Creature,
                    null);
            }
            return;
        }
        await base.BeforeFlush(choiceContext, player);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (ResolveVariant() != SocratesWeightVariant.None) return;
        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (_invalidPlotinusPayload is not null || !IsPlotinusRoute()
            || cardPlay.Player != Owner || Owner.PlayerCombatState is not { } combatState) return;
        _plotinusCallbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_plotinusCallbacks.Add(cardPlay)) return;
        WesternPracticeCardKind kind = cardPlay.Card.Type switch
        {
            CardType.Attack => WesternPracticeCardKind.Attack,
            CardType.Skill => WesternPracticeCardKind.Skill,
            CardType.Power => WesternPracticeCardKind.Power,
            _ => WesternPracticeCardKind.Other,
        };
        _plotinusPractice.RecordPlay(combatState.TurnNumber, cardPlay.Card.Id.ToString(), kind,
            cardPlay.IsAutoPlay);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext,
        CombatSide side, IEnumerable<Creature> participants)
    {
        Creature[] members = participants.ToArray();
        await base.AfterSideTurnEnd(choiceContext, side, members);
        if (_invalidPlotinusPayload is not null || side != CombatSide.Player
            || !members.Contains(Owner.Creature)
            || Owner.PlayerCombatState is not { } combatState) return;
        int block = _plotinusPractice.CloseTurn(combatState.TurnNumber);
        if (block != 5 || !IsPlotinusRoute()) return;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Unpowered,
            cardPlay: null, fast: true);
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (ResolveVariant() != SocratesWeightVariant.None)
        {
            _weightState.BeginCombat();
            _markedCards = null;
            return;
        }
        await base.AfterCombatEnd(room);
        if (_invalidPlotinusPayload is null) _plotinusPractice.BeginCombat();
        _plotinusCallbacks = null;
    }

    private bool IsPlotinusRoute()
    {
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        return run is { CurrentActIndex: 2 } && run.Players.Count == 1
            && ReferenceEquals(run.Players[0], Owner) && IsSoleDoctrine
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.WesternJourney is { } journey
            && shared.PlotinusCommonGround is { EdgeCommitted: true, Closed: true } state
            && PlotinusCommonGroundFlow.IsRouteConsistent(state, journey);
    }
}
