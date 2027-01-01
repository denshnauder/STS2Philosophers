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
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class DescartesThinkingLens : WesternPracticeRelic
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
        if (_spinozaPractice is not null && SpinozaCombatPracticeState.TryRestore(_spinozaPractice.Encode(), out var copy_spinozaPractice))
            _spinozaPractice = copy_spinozaPractice;
        if (_leibnizPractice is not null && LeibnizCombatPracticeState.TryRestore(_leibnizPractice.Encode(), out var copy_leibnizPractice))
            _leibnizPractice = copy_leibnizPractice;
        if (_hegelPractice is not null && HegelCombatPracticeState.TryRestore(_hegelPractice.Encode(), out var copy_hegelPractice))
            _hegelPractice = copy_hegelPractice;
        _lensState = _lensState.CopyForRelic();
        if (_lensCallbacks is not null) _lensCallbacks = new(_lensCallbacks, _lensCallbacks.Comparer);
        if (_spinozaCallbacks is not null) _spinozaCallbacks = new(_spinozaCallbacks, _spinozaCallbacks.Comparer);
        if (_leibnizCallbacks is not null) _leibnizCallbacks = new(_leibnizCallbacks, _leibnizCallbacks.Comparer);
        if (_hegelCallbacks is not null) _hegelCallbacks = new(_hegelCallbacks, _hegelCallbacks.Comparer);
    }

    protected override string ProblemId => "SELF_AND_OTHER";
    protected override string ResourceName => "descartes_thinking_lens";

    private const string TitleSuffixVarName = "LensTitleSuffix";
    private const string EffectBodyVarName = "LensEffectBody";

    private DescartesThinkingLensState _lensState = new();
    private string _lensVariantPayload = string.Empty;
    private HashSet<CardPlay>? _lensCallbacks;

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string LensVariantPayload
    {
        get => _lensVariantPayload;
        private set
        {
            AssertMutable();
            _lensVariantPayload = DescartesThinkingLensState.EncodeVariant(
                DescartesThinkingLensState.ParseVariant(value));
            SyncLensDynamicVars();
        }
    }

    internal DescartesLensVariant ResolveVariant() =>
        DescartesThinkingLensState.ParseVariant(_lensVariantPayload);

    internal void ConfigureVariant(DescartesLensVariant variant)
    {
        AssertMutable();
        _lensVariantPayload = DescartesThinkingLensState.EncodeVariant(variant);
        SyncLensDynamicVars();
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new StringVar(TitleSuffixVarName, string.Empty),
        new StringVar(EffectBodyVarName, string.Empty),
    ];

    private void SyncLensDynamicVars()
    {
        if (!IsMutable) return;
        DescartesLensVariant variant = ResolveVariant();
        string suffixKey = variant switch
        {
            DescartesLensVariant.Empirical => "DESCARTES_THINKING_LENS.empirical.suffix",
            DescartesLensVariant.Legislation => "DESCARTES_THINKING_LENS.legislation.suffix",
            DescartesLensVariant.Intuition => "DESCARTES_THINKING_LENS.intuition.suffix",
            DescartesLensVariant.Subtlety => "DESCARTES_THINKING_LENS.subtlety.suffix",
            _ => string.Empty,
        };
        string bodyKey = variant switch
        {
            DescartesLensVariant.Empirical => "DESCARTES_THINKING_LENS.empirical.body",
            DescartesLensVariant.Legislation => "DESCARTES_THINKING_LENS.legislation.body",
            DescartesLensVariant.Intuition => "DESCARTES_THINKING_LENS.intuition.body",
            DescartesLensVariant.Subtlety => "DESCARTES_THINKING_LENS.subtlety.body",
            _ => "DESCARTES_THINKING_LENS.legacy.body",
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

    private SpinozaCombatPracticeState? _spinozaPractice;
    private string? _invalidSpinozaPayload;
    private HashSet<CardPlay>? _spinozaCallbacks;
    private LeibnizCombatPracticeState? _leibnizPractice;
    private string? _invalidLeibnizPayload;
    private HashSet<CardPlay>? _leibnizCallbacks;
    private HegelCombatPracticeState? _hegelPractice;
    private string? _invalidHegelPayload;
    private HashSet<CardPlay>? _hegelCallbacks;

    private SpinozaCombatPracticeState SpinozaPractice => _spinozaPractice ??= new();

    private LeibnizCombatPracticeState LeibnizPractice =>
        _leibnizPractice ??= LeibnizCombatPracticeState.CreateDefault();

    private HegelCombatPracticeState HegelPractice =>
        _hegelPractice ??= HegelCombatPracticeState.CreateDefault();

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string LeibnizPracticePayload
    {
        get => _invalidLeibnizPayload
            ?? _leibnizPractice?.Encode() ?? LeibnizCombatPracticeState.CreateDefault().Encode();
        private set
        {
            AssertMutable();
            if (LeibnizCombatPracticeState.TryRestore(value, out LeibnizCombatPracticeState restored))
            {
                _leibnizPractice = restored;
                _invalidLeibnizPayload = null;
            }
            else _invalidLeibnizPayload = value;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string HegelPracticePayload
    {
        get => _invalidHegelPayload
            ?? _hegelPractice?.Encode() ?? HegelCombatPracticeState.CreateDefault().Encode();
        private set
        {
            AssertMutable();
            if (HegelCombatPracticeState.TryRestore(value, out HegelCombatPracticeState restored))
            {
                _hegelPractice = restored;
                _invalidHegelPayload = null;
                _hegelCallbacks = null;
            }
            else _invalidHegelPayload = value;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string SpinozaPracticePayload
    {
        get => _invalidSpinozaPayload
            ?? _spinozaPractice?.Encode() ?? string.Empty;
        private set
        {
            AssertMutable();
            if (SpinozaCombatPracticeState.TryRestore(value, out SpinozaCombatPracticeState restored))
            {
                _spinozaPractice = restored;
                _invalidSpinozaPayload = null;
                _spinozaCallbacks = null;
            }
            else _invalidSpinozaPayload = value;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            IEnumerable<IHoverTip> tips = base.ExtraHoverTips;
            if (_invalidSpinozaPayload is null
                && TryGetSpinozaDisposition(out SpinozaDisposition disposition))
            {
                string branch = disposition.ToString().ToLowerInvariant();
                tips = tips.Concat([new HoverTip(
                    new LocString("relics", $"DESCARTES_THINKING_LENS.spinoza.{branch}.title"),
                    new LocString("relics", $"DESCARTES_THINKING_LENS.spinoza.{branch}.description"))]);
            }
            if (_invalidLeibnizPayload is null
                && TryGetLeibnizDisposition(out LeibnizDisposition leibnizDisposition))
            {
                string branch = leibnizDisposition.ToString().ToLowerInvariant();
                tips = tips.Concat([new HoverTip(
                    new LocString("relics", $"DESCARTES_THINKING_LENS.leibniz.{branch}.title"),
                    new LocString("relics", $"DESCARTES_THINKING_LENS.leibniz.{branch}.description"))]);
            }
            if (_invalidHegelPayload is null && TryGetHegelDisposition())
            {
                tips = tips.Concat([new HoverTip(
                    new LocString("relics", "DESCARTES_THINKING_LENS.hegel.title"),
                    new LocString("relics", "DESCARTES_THINKING_LENS.hegel.description"))]);
            }
            return tips;
        }
    }

    public override async Task BeforeCombatStart()
    {
        _lensState.BeginCombat();
        _lensCallbacks = null;
        SyncLensDynamicVars();
        if (ResolveVariant() != DescartesLensVariant.None)
            return;

        await base.BeforeCombatStart();
        if (_invalidSpinozaPayload is null
            && TryGetSpinozaDisposition(out _)
            && TrySpinozaCombatKey(out string key)
            && SpinozaPractice.BeginCombat(key))
            _spinozaCallbacks = null;

        if (_invalidLeibnizPayload is null
            && TryGetLeibnizDisposition(out _)
            && TrySpinozaCombatKey(out string leibnizKey)
            && LeibnizPractice.BeginCombat(leibnizKey))
            _leibnizCallbacks = null;

        if (_invalidHegelPayload is null
            && TryGetHegelDisposition()
            && TrySpinozaCombatKey(out string hegelKey)
            && HegelPractice.BeginCombat(hegelKey))
            _hegelCallbacks = null;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _lensState.BeginCombat();
        _lensCallbacks = null;
        return ResolveVariant() != DescartesLensVariant.None
            ? Task.CompletedTask
            : base.AfterCombatEnd(room);
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (ResolveVariant() != DescartesLensVariant.None)
        {
            if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
            {
                _lensState.BeginTurn();
                _lensCallbacks = null;
            }
            return;
        }

        await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
        if (side != CombatSide.Player
            || Owner is not { } owner
            || !participants.Contains(owner.Creature)
            || owner.PlayerCombatState is not { } state
            || state.TurnNumber <= 0
            || _invalidLeibnizPayload is not null
            || !TryGetLeibnizDisposition(out _)
            || !TrySpinozaCombatKey(out string key)) return;
        if (LeibnizPractice.BeginCombat(key)) _leibnizCallbacks = null;
        LeibnizPractice.StartTurn(key, state.TurnNumber);
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (ResolveVariant() == DescartesLensVariant.Intuition)
        {
            await HandleIntuitionTopTwoAsync(choiceContext, player);
            return;
        }
        await base.BeforeHandDraw(player, choiceContext, combatState);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        DescartesLensVariant variant = ResolveVariant();
        if (variant != DescartesLensVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
            if (variant == DescartesLensVariant.Empirical)
            {
                bool anyAttacking = Owner.Creature.CombatState is { } cs
                    && cs.Enemies.Any(e => e.IsAlive && e.Monster is { IntendsToAttack: true });
                _lensState.SampleEmpiricalIntent(anyAttacking);
            }
            else if (variant == DescartesLensVariant.Legislation && _lensState.TryClaimLegislationOpening())
            {
                Flash();
                await PowerCmd.Apply<PlatingPower>(
                    choiceContext,
                    Owner.Creature,
                    DescartesThinkingLensState.LegislationOpeningPlating,
                    Owner.Creature,
                    null);
            }
            return;
        }

        await base.AfterPlayerTurnStart(choiceContext, player);
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal cost, out decimal modifiedCost)
    {
        DescartesLensVariant variant = ResolveVariant();
        if (variant != DescartesLensVariant.None)
        {
            modifiedCost = cost;
            if (variant != DescartesLensVariant.Empirical || !IsMutable || Owner is null || card.Owner != Owner)
                return false;
            if (!_lensState.EmpiricalIntentSampled && Owner.Creature.CombatState is { } cs)
            {
                bool anyAttacking = cs.Enemies.Any(e => e.IsAlive && e.Monster is { IntendsToAttack: true });
                _lensState.SampleEmpiricalIntent(anyAttacking);
            }
            if (!_lensState.CanDiscountEmpirical(
                card.Type == CardType.Skill,
                card.Type == CardType.Attack,
                card.EnergyCost.CostsX))
            {
                return false;
            }
            modifiedCost = Math.Max(0m, cost - 1m);
            return modifiedCost != cost;
        }

        return base.TryModifyEnergyCostInCombat(card, cost, out modifiedCost);
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (ResolveVariant() == DescartesLensVariant.Intuition)
        {
            await HandleIntuitionRetainAsync(choiceContext, player);
            return;
        }
        await base.BeforeFlush(choiceContext, player);
    }

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (ResolveVariant() == DescartesLensVariant.Subtlety)
        {
            await HandleSubtletyDiscardOrExhaustAsync(choiceContext, card);
            return;
        }
        await base.AfterCardDiscarded(choiceContext, card);
    }

    public override async Task AfterCardExhausted(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool causedByEthereal)
    {
        if (ResolveVariant() == DescartesLensVariant.Subtlety)
        {
            await HandleSubtletyDiscardOrExhaustAsync(choiceContext, card);
            return;
        }
        await base.AfterCardExhausted(choiceContext, card, causedByEthereal);
    }

    internal async Task<CardModel?> HandleIntuitionTopTwoAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedToBottom = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() != DescartesLensVariant.Intuition
            || !_lensState.TryClaimIntuitionTopCheck())
        {
            return null;
        }
        if (Owner.PlayerCombatState is not { } combat || combat.DrawPile.Cards.Count == 0 || skipSelection)
            return null;

        List<CardModel> topTwo = combat.DrawPile.Cards.Take(2).ToList();
        CardModel? selected;
        if (preselectedToBottom is not null)
        {
            selected = topTwo.FirstOrDefault(c => ReferenceEquals(c, preselectedToBottom));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "DESCARTES_THINKING_LENS.intuition.topPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, topTwo, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null) return null;
        Flash();
        combat.DrawPile.MoveToBottomInternal(selected);
        return selected;
    }

    internal async Task<CardModel?> HandleIntuitionRetainAsync(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? preselectedRetain = null,
        bool skipSelection = false)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)
            || ResolveVariant() != DescartesLensVariant.Intuition
            || !_lensState.TryClaimIntuitionRetain())
        {
            return null;
        }
        if (Owner.PlayerCombatState is not { } combat || combat.Hand.Cards.Count == 0 || skipSelection)
            return null;

        List<CardModel> handCards = combat.Hand.Cards.ToList();
        CardModel? selected;
        if (preselectedRetain is not null)
        {
            selected = handCards.FirstOrDefault(c => ReferenceEquals(c, preselectedRetain));
        }
        else
        {
            var prefs = new CardSelectorPrefs(
                new LocString("relics", "DESCARTES_THINKING_LENS.intuition.retainPrompt"), 0, 1);
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, handCards, Owner, prefs)).FirstOrDefault();
        }

        if (selected is null) return null;
        Flash();
        selected.GiveSingleTurnRetain();
        return selected;
    }

    private async Task HandleSubtletyDiscardOrExhaustAsync(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(card.Owner, Owner)
            || ResolveVariant() != DescartesLensVariant.Subtlety
            || !_lensState.TryClaimSubtletyDiscardOrExhaust())
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(DescartesThinkingLensState.SubtletyEnergy, Owner);
        await CardPileCmd.Draw(choiceContext, DescartesThinkingLensState.SubtletyDraw, Owner);
        if (Owner.Creature.CombatState is CombatState combatState)
        {
            CardModel dazed = combatState.CreateCard(ModelDb.Card<Dazed>(), Owner);
            await CardPileCmd.Add(dazed, PileType.Discard, CardPilePosition.Bottom, this);
        }
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (ResolveVariant() != DescartesLensVariant.None) return;
        await base.AfterPlayerTurnStartLate(choiceContext, player);
        if (!ReferenceEquals(player, Owner)
            || Owner?.PlayerCombatState is not { TurnNumber: 2 } state
            || _invalidLeibnizPayload is not null
            || !TryGetLeibnizDisposition(out LeibnizDisposition disposition)
            || !TrySpinozaCombatKey(out string key)) return;
        if (!LeibnizPractice.TryClaimEnergy(key, state.TurnNumber, disposition)) return;
        Flash();
        await PlayerCmd.GainEnergy(1m, Owner);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        DescartesLensVariant variant = ResolveVariant();
        if (variant != DescartesLensVariant.None)
        {
            if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;
            _lensCallbacks ??= new(ReferenceEqualityComparer.Instance);
            if (!_lensCallbacks.Add(cardPlay)) return;

            if (variant == DescartesLensVariant.Empirical)
            {
                if (!_lensState.EmpiricalIntentSampled && Owner.Creature.CombatState is { } cs)
                {
                    bool anyAttacking = cs.Enemies.Any(e => e.IsAlive && e.Monster is { IntendsToAttack: true });
                    _lensState.SampleEmpiricalIntent(anyAttacking);
                }
                DescartesEmpiricalOutcome outcome = _lensState.TryConsumeEmpirical(
                    cardPlay.Card.Type == CardType.Skill,
                    cardPlay.Card.Type == CardType.Attack);
                if (outcome == DescartesEmpiricalOutcome.SkillDiscountConsumed)
                {
                    Flash();
                }
                else if (outcome == DescartesEmpiricalOutcome.AttackDiscountAndDraw)
                {
                    Flash();
                    await CardPileCmd.Draw(choiceContext, 1m, Owner);
                }
            }
            else if (variant == DescartesLensVariant.Legislation)
            {
                int effectiveCost = cardPlay.Card.EnergyCost.CostsX
                    ? -1
                    : Math.Max(0, cardPlay.Resources.EnergyValue);
                if (_lensState.ObserveLegislationCardPlayed(effectiveCost))
                {
                    Flash();
                    await PowerCmd.Apply<StretchPower>(
                        choiceContext,
                        Owner.Creature,
                        DescartesThinkingLensState.LegislationStretch,
                        Owner.Creature,
                        null);
                    await PowerCmd.Apply<VigorPower>(
                        choiceContext,
                        Owner.Creature,
                        DescartesThinkingLensState.LegislationVigor,
                        Owner.Creature,
                        null);
                }
            }
            return;
        }

        if (Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
        {
            await base.AfterCardPlayed(choiceContext, cardPlay);
            return;
        }

        if (_invalidLeibnizPayload is null
            && TryGetLeibnizDisposition(out LeibnizDisposition leibnizDisposition)
            && TrySpinozaCombatKey(out string leibnizKey)
            && Owner?.PlayerCombatState is { TurnNumber: > 0 } leibnizState)
        {
            LeibnizCombatPracticeState practice = LeibnizPractice;
            if (practice.BeginCombat(leibnizKey)) _leibnizCallbacks = null;
            if (!(_leibnizCallbacks ??= new HashSet<CardPlay>(ReferenceEqualityComparer.Instance))
                .Add(cardPlay))
            {
                await base.AfterCardPlayed(choiceContext, cardPlay);
                return;
            }
            int turn = leibnizState.TurnNumber;
            await base.AfterCardPlayed(choiceContext, cardPlay);
            if (_invalidLeibnizPayload is not null || !ReferenceEquals(_leibnizPractice, practice)
                || !TryGetLeibnizDisposition(out LeibnizDisposition currentLeibniz)
                || currentLeibniz != leibnizDisposition
                || !TrySpinozaCombatKey(out string currentLeibnizKey)
                || currentLeibnizKey != leibnizKey
                || Owner?.PlayerCombatState?.TurnNumber != turn) return;

            LeibnizPracticeCardKind kind = cardPlay.Card.Type switch
            {
                CardType.Attack => LeibnizPracticeCardKind.Attack,
                CardType.Skill => LeibnizPracticeCardKind.Skill,
                _ => LeibnizPracticeCardKind.Other,
            };
            LeibnizPracticeReward leibnizReward = practice.ObserveManual(
                leibnizKey, turn, leibnizDisposition, kind);
            switch (leibnizReward)
            {
                case LeibnizPracticeReward.Block4:
                    Flash();
                    await CreatureCmd.GainBlock(Owner.Creature, 4, ValueProp.Unpowered,
                        cardPlay: null, fast: true);
                    break;
                case LeibnizPracticeReward.Draw1:
                    Flash();
                    await CardPileCmd.Draw(choiceContext, 1m, Owner);
                    break;
            }
            return;
        }

        if (_invalidHegelPayload is null
            && TryGetHegelDisposition()
            && TrySpinozaCombatKey(out string hegelKey))
        {
            HegelCombatPracticeState practice = HegelPractice;
            if (practice.BeginCombat(hegelKey)) _hegelCallbacks = null;
            if (!(_hegelCallbacks ??= new HashSet<CardPlay>(ReferenceEqualityComparer.Instance))
                .Add(cardPlay))
            {
                await base.AfterCardPlayed(choiceContext, cardPlay);
                return;
            }
            await base.AfterCardPlayed(choiceContext, cardPlay);
            if (_invalidHegelPayload is not null || !ReferenceEquals(_hegelPractice, practice)
                || !TryGetHegelDisposition()
                || !TrySpinozaCombatKey(out string currentHegelKey) || currentHegelKey != hegelKey)
                return;

            HegelPracticeCardKind kind = cardPlay.Card.Type switch
            {
                CardType.Attack => HegelPracticeCardKind.Attack,
                CardType.Skill => HegelPracticeCardKind.Skill,
                _ => HegelPracticeCardKind.Other,
            };
            if (practice.ObserveManual(hegelKey, kind) != HegelPracticeReward.DrawAndBlock) return;
            Flash();
            await CardPileCmd.Draw(choiceContext, 1m, Owner!);
            await CreatureCmd.GainBlock(Owner!.Creature, 4, ValueProp.Unpowered,
                cardPlay: null, fast: true);
            return;
        }

        if (_invalidSpinozaPayload is not null
            || !TryGetSpinozaDisposition(out SpinozaDisposition disposition)
            || !TrySpinozaCombatKey(out string key))
        {
            await base.AfterCardPlayed(choiceContext, cardPlay);
            return;
        }

        if (SpinozaPractice.BeginCombat(key)) _spinozaCallbacks = null;
        if (!(_spinozaCallbacks ??= new HashSet<CardPlay>(ReferenceEqualityComparer.Instance))
            .Add(cardPlay))
        {
            await base.AfterCardPlayed(choiceContext, cardPlay);
            return;
        }

        await base.AfterCardPlayed(choiceContext, cardPlay);
        if (!TryGetSpinozaDisposition(out SpinozaDisposition current) || current != disposition
            || !TrySpinozaCombatKey(out string currentKey) || currentKey != key) return;
        Player? owner = Owner;
        if (owner is null) return;

        bool isAttack = cardPlay.Card.Type == CardType.Attack;
        bool isSkill = cardPlay.Card.Type == CardType.Skill;
        bool isSingleEnemyTarget = cardPlay.Card.TargetType == TargetType.AnyEnemy;

        SpinozaPracticeReward reward = SpinozaPractice.Observe(
            key, disposition, isAttack, isSkill, isSingleEnemyTarget);

        switch (reward)
        {
            case SpinozaPracticeReward.Weak:
                if (cardPlay.Card.TargetType != TargetType.AnyEnemy) break;
                Creature? target = cardPlay.Target;
                if (target is null || !target.IsEnemy || !target.IsAlive) break;
                ICombatState? combatState = owner.Creature.CombatState;
                if (combatState is null || !combatState.Enemies.Contains(target)) break;
                Flash();
                await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m,
                    owner.Creature, cardPlay.Card);
                break;
            case SpinozaPracticeReward.Draw:
                Flash();
                await CardPileCmd.Draw(choiceContext, 1m, owner);
                break;
        }
    }

    private bool TryGetSpinozaDisposition(out SpinozaDisposition disposition)
    {
        disposition = SpinozaDisposition.None;
        if (!IsMutable || Owner is null
            || !Owner.Relics.Any(relic => ReferenceEquals(relic, this))) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex is not (1 or 2) || run.Players.Count != 1
            || !ReferenceEquals(run.Players[0], Owner) || !IsSoleDoctrine
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey
            || journey.CurrentNodeId != "BARUCH_SPINOZA__BEING_AND_CHANGE__CORE"
            || !journey.CompletedEdgeIds.Contains("WESTERN_EDGE_023")
            || !journey.SeenThinkerIds.Contains("BARUCH_SPINOZA")
            || journey.LastFixedAct is not (2 or 3)
            || shared.SpinozaCauseNetwork is not { } state
            || !state.Closed || !state.EdgeCommitted || !state.IsUsable()
            || state.Disposition is not (SpinozaDisposition.Intervened
                or SpinozaDisposition.Reordered))
            return false;
        disposition = state.Disposition;
        return true;
    }

    private bool TryGetLeibnizDisposition(out LeibnizDisposition disposition)
    {
        disposition = LeibnizDisposition.None;
        if (!IsMutable || Owner is null
            || !Owner.Relics.Any(relic => ReferenceEquals(relic, this))) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex != 2 || run.Players.Count != 1
            || manager.NetService?.Type != NetGameType.Singleplayer
            || !ReferenceEquals(run.Players[0], Owner) || !IsSoleDoctrine
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.CurrentDoctrine is not { ThinkerId: "DESCARTES", DoctrineId: "DESCARTES_THINKING_LENS" }
            || shared.WesternJourney is not { } journey
            || journey.CurrentNodeId != LeibnizHarmonyState.AdoptedNodeId
            || !journey.CompletedEdgeIds.Contains(LeibnizHarmonyState.CompletionEdgeId)
            || !journey.CompletedEdgeIds.Contains(LeibnizHarmonyState.PredecessorEdgeId)
            || journey.CompletedEdgeIds.Contains("WESTERN_EDGE_024")
            || journey.LastFixedAct != 3
            || journey.RetainedEnding
            || shared.LeibnizHarmony is not { } state
            || !state.Closed || !state.EdgeCommitted || !state.IsUsable()
            || state.InstanceId != LeibnizHarmonyState.BuildInstanceId(run.Rng.Seed)
            || state.SpinozaInstanceId != $"SPINOZA_CAUSE_NETWORK:{run.Rng.Seed}:2"
            || state.Disposition is not (LeibnizDisposition.Independent or LeibnizDisposition.Coordinated)
            || shared.SpinozaCauseNetwork is not { } spinoza
            || !LeibnizHarmonyFlow.IsRouteConsistent(state, journey, spinoza))
            return false;
        disposition = state.Disposition;
        return true;
    }

    private bool TryGetHegelDisposition()
    {
        if (!IsMutable || Owner is null
            || !Owner.Relics.Any(relic => ReferenceEquals(relic, this))) return false;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run is null || run.CurrentActIndex != 2 || run.Players.Count != 1
            || manager.NetService?.Type != NetGameType.Singleplayer
            || !ReferenceEquals(run.Players[0], Owner) || !IsSoleDoctrine
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared.WesternJourney is not { } journey
            || journey.CurrentNodeId != HegelSubstanceSubjectState.AdoptedNodeId
            || !journey.CompletedEdgeIds.Contains(HegelSubstanceSubjectState.RequiredEdgeId)
            || !journey.CompletedEdgeIds.Contains(HegelSubstanceSubjectState.CompletionEdgeId)
            || journey.LastFixedAct != 3
            || journey.RetainedEnding
            || shared.HegelSubstanceSubject is not { } state
            || !state.Closed || !state.EdgeCommitted || !state.IsUsable()
            || state.InstanceId != $"HEGEL_SUBSTANCE_SUBJECT:{run.Rng.Seed}:3"
            || !HegelSubstanceSubjectFlow.IsRouteConsistent(state, journey)) return false;
        return true;
    }

    private bool TrySpinozaCombatKey(out string key)
    {
        key = string.Empty;
        RunManager manager = RunManager.Instance;
        RunState? run = manager.IsInProgress ? manager.DebugOnlyGetState() : null;
        if (run?.CurrentRoom is not CombatRoom room) return false;
        key = $"{run.CurrentActIndex}:{run.ActFloor}:{room.Id}";
        return true;
    }
}
