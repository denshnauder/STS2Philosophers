using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public abstract class WesternPracticeRelic : RelicModel
{
    private readonly record struct CostQuote(
        decimal CostBeforeThisRelic,
        bool CostsX,
        WesternEntryCostEffect Effect);

    protected abstract string ProblemId { get; }
    protected abstract string ResourceName { get; }
    protected virtual bool UseNamedCategory => false;
    protected virtual bool UseCategoryDiscount => true;
    protected virtual bool UseConventionDiscount => true;
    private protected WesternPracticeCardKind CurrentLawKind => Practice.LawKind;
    internal bool CanOfferNativeQuestion => IsMutable && Owner is not null && IsSoleDoctrine
        && Owner.Relics.Any(relic => ReferenceEquals(relic, this));

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    private WesternEntryPracticeState? _practice;
    private WesternPracticeState? _nodePractice;
    private HashSet<object>? _callbacks;
    private CardModel? _currentCard;
    private CardModel? _practiceCard;
    private CardModel? _flowReleasePrepared;
    private bool _restoreTrackedCards;
    private Dictionary<CardModel, CostQuote> _costQuotes = new(ReferenceEqualityComparer.Instance);
    private Dictionary<CardPlay, CostQuote>? _paidCostQuotes;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _costQuotes = new(_costQuotes, _costQuotes.Comparer);
        if (_paidCostQuotes is not null) _paidCostQuotes = new(_paidCostQuotes, _paidCostQuotes.Comparer);
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
        if (_practice is not null) _practice = WesternEntryPracticeStateCodec.Restore(PracticePayload, ProblemId);
        if (_nodePractice is not null) _nodePractice = WesternPracticeStateCodec.RestoreNode(NodePracticePayload);
    }

    private WesternEntryPracticeState Practice =>
        _practice ??= new WesternEntryPracticeState { ProblemId = ProblemId };

    public override RelicRarity Rarity => RelicRarity.None;
    public override string PackedIconPath => $"res://STS2Philosophers/images/{ResourceName}.svg";
    protected override string PackedIconOutlinePath => $"res://STS2Philosophers/images/{ResourceName}_outline.svg";
    protected override string BigIconPath => PackedIconPath;
    public override bool ShowCounter => CombatManager.Instance.IsInProgress && Practice.CombatActive;
    public override int DisplayAmount => ProblemId switch
    {
        WesternEntryPracticeState.BeingAndChange => Practice.CurrentCardModelId.Length == 0 ? 0
            : Practice.CanReleaseCurrent ? 2 : 1,
        WesternEntryPracticeState.KnowledgeAndDoubt =>
            Practice.OpeningStage is WesternOpeningStage.Completed or WesternOpeningStage.Failed ? 1 : 0,
        WesternEntryPracticeState.VirtueAndHappiness => Practice.PracticeWaits,
        WesternEntryPracticeState.FreedomAndInstitutions => Practice.LawKind switch
        {
            WesternPracticeCardKind.Attack => 1,
            WesternPracticeCardKind.Skill => 2,
            _ => 0,
        },
        WesternEntryPracticeState.SelfAndOther => Practice.OtherCombatId is null ? 0 : 1,
        WesternEntryPracticeState.LanguageAndMeaning => Practice.CategoryDiscountsRemaining,
        WesternEntryPracticeState.HistoryAndPower =>
            Practice.ConventionCardModelId.Length > 0 && !Practice.ConventionUsed ? 1 : 0,
        _ => 0,
    };

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (ProblemId == WesternEntryPracticeState.HistoryAndPower && IsMutable
                && Owner?.PlayerCombatState is not null && IsSoleDoctrine)
            {
                string convention = Practice.ConventionCardModelId.Length == 0 ? "unformed"
                    : Practice.ConventionUsed ? "spent" : "ready";
                List<IHoverTip> conventionTips = [new HoverTip(new LocString("relics", "ROUSSEAU_UNCARVED_STONE.convention.title"),
                    new LocString("relics", $"ROUSSEAU_UNCARVED_STONE.convention.{convention}"))];
                string[] identity = Practice.ConventionCardModelId.Split('.');
                if (identity is ["CARD", var entry]
                    && ModelDb.GetByIdOrNull<CardModel>(new ModelId("CARD", entry)) is { } card)
                    conventionTips.Add(new CardHoverTip(card));
                return conventionTips;
            }
            if (ProblemId == WesternEntryPracticeState.SelfAndOther && IsMutable
                && Owner?.PlayerCombatState is not null && IsSoleDoctrine)
            {
                string response = Practice.OtherCombatId is null ? "unbound"
                    : Practice.OtherResponseUsed ? "spent"
                    : Practice.Turn <= Practice.OtherBoundTurn ? "waiting"
                    : Practice.OtherIntendsAttack == true ? "skill" : "target";
                return [new HoverTip(new LocString("relics", "DESCARTES_THINKING_LENS.response.title"),
                    new LocString("relics", $"DESCARTES_THINKING_LENS.response.{response}"))];
            }
            if (ProblemId != WesternEntryPracticeState.BeingAndChange || !IsMutable
                || Owner?.PlayerCombatState is null || !IsSoleDoctrine) return [];
            string key = _currentCard is null ? (Practice.FlowDrawClaimed ? "spent" : "waiting")
                : Practice.CanReleaseCurrent ? "ready" : "held";
            List<IHoverTip> tips = [new HoverTip(new LocString("relics", "HERACLITUS_LYRE.tension.title"),
                new LocString("relics", $"HERACLITUS_LYRE.tension.{key}"))];
            if (_currentCard is not null) tips.Add(new CardHoverTip(_currentCard));
            return tips;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string NodePracticePayload
    {
        get => _nodePractice is null || _nodePractice.NodeId.Length == 0
            ? string.Empty : WesternPracticeStateCodec.Encode(_nodePractice);
        set
        {
            AssertMutable();
            _nodePractice = WesternPracticeStateCodec.RestoreNode(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string PracticePayload
    {
        get => _practice is null ? string.Empty : WesternEntryPracticeStateCodec.Encode(_practice);
        set
        {
            AssertMutable();
            _practice = WesternEntryPracticeStateCodec.Restore(value, ProblemId);
            ResetRuntimeTracking(restoreTrackedCards: true);
        }
    }

    // Also guards debug grants: a Western carrier cannot add a second major doctrine.
    protected bool IsSoleDoctrine => Owner.Relics.Count(relic => relic is WesternPracticeRelic) == 1
        && !Owner.Relics.Any(relic => relic is KongziMuduo or KongziQingYuPei or MengziXiongZhang
            or XunziShengMo or MoziMoSeZhuJian or MoziShouChengTu or LaoziWuWeiShuJian
            or LaoziShuiYu or QinGuliShouChengXie or ZhuangziDaHu or YangzhuQuanShengBi or HuishiLiWuChou);

    public override Task BeforeCombatStart()
    {
        Practice.BeginCombat(ProblemId);
        BindNodePractice();
        ResetRuntimeTracking();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    private void BindNodePractice()
    {
        _nodePractice = WesternPracticeStateCodec.RestoreNode(NodePracticePayload);
        if (Owner?.RunState is not RunState run
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.WesternJourney is not { } journey
            || !WesternNodePracticePolicy.ShouldBindNode(journey.CurrentNodeId))
        {
            _nodePractice = null;
            return;
        }
        if (_nodePractice.NodeId != journey.CurrentNodeId)
        {
            var candidate = new WesternPracticeState();
            _nodePractice = candidate.TryBindNode(journey.CurrentNodeId) ? candidate : null;
            if (_nodePractice is null) return;
        }
        // A new combat (different identity) resets turn/dedup state; a same-combat
        // restore keeps saved progress and any pending reward.
        _nodePractice.BeginCombat(CombatIdentity());
    }

    private string CombatIdentity()
    {
        if (Owner?.RunState is RunState run && run.CurrentRoom is CombatRoom { Id: int roomId })
            return $"{run.CurrentActIndex}:{run.ActFloor}:{roomId}";
        return string.Empty;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player
            && participants.Contains(Owner.Creature)
            && Owner.PlayerCombatState is { } state
            && Practice.BeginTurn(state.TurnNumber))
        {
            _nodePractice?.BeginTurn(state.TurnNumber);
            _callbacks = null;
            _currentCard = null;
            _flowReleasePrepared = null;
            _costQuotes.Clear();
            _paidCostQuotes = null;
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool fromHandDraw)
    {
        if (fromHandDraw
            && card.Owner == Owner
            && card.Pile is { Type: PileType.Hand } drawnPile
            && IsSoleDoctrine
            && Practice.ObserveDraw(CardId(card), KindOf(card), card.Keywords.Contains(CardKeyword.Exhaust)))
        {
            _currentCard = card;
            // Reuse the native keyword renderer, rather than adding an overlay or popup.
            NCard.FindOnTable(card)?.UpdateVisuals(drawnPile.Type, CardPreviewMode.Normal);
            Flash();
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }

    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        return ProblemId == WesternEntryPracticeState.BeingAndChange && IsSoleDoctrine
            && card.Owner == Owner && ReferenceEquals(card, _currentCard) && Practice.CanRetainCurrent
            && card.Pile?.Type == PileType.Hand && keywords.Add(CardKeyword.Retain);
    }

    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card.Owner != Owner || !IsSoleDoctrine)
            return cardLocation;
        ResolveTrackedCards();
        if (ProblemId == WesternEntryPracticeState.VirtueAndHappiness)
            return !isAutoPlay && ReferenceEquals(card, _practiceCard)
                ? cardLocation with { pileType = PileType.Exhaust } : cardLocation;
        if (ProblemId != WesternEntryPracticeState.BeingAndChange) return cardLocation;
        if (!ReferenceEquals(card, _currentCard)) return cardLocation;
        // The engine freezes the result pile before BeforeCardPlayed, and after moving to Play.
        // Freeze the draw entitlement here too: effects during OnPlay cannot create it retroactively.
        _flowReleasePrepared = !isAutoPlay && Practice.CanReleaseCurrent ? card : null;
        return _flowReleasePrepared is not null ? cardLocation with { pileType = PileType.Exhaust } : cardLocation;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (ProblemId == WesternEntryPracticeState.BeingAndChange && ReferenceEquals(card, _currentCard)
            && oldPileType == PileType.Hand && card.Pile?.Type is not (PileType.Hand or PileType.Play))
        {
            Practice.ObserveTrackedCardDeparture(true, false);
            _currentCard = null;
            _flowReleasePrepared = null;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal cost,
        out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (card.Owner != Owner || !IsSoleDoctrine
            || ProblemId == WesternEntryPracticeState.LanguageAndMeaning && !UseCategoryDiscount
            || ProblemId == WesternEntryPracticeState.HistoryAndPower && !UseConventionDiscount) return false;

        ResolveTrackedCards();
        bool trackedPractice = ReferenceEquals(card, _practiceCard);
        WesternEntryCostChange change = Practice.GetCostChange(
            CardId(card),
            KindOf(card),
            cost,
            card.EnergyCost.CostsX,
            trackedPractice,
            (ProblemId == WesternEntryPracticeState.SelfAndOther
                ? DescartesThinkingLensTargetContext.Resolve(card) : card.CurrentTarget)?.CombatId,
            UseNamedCategory);
        _costQuotes[card] = new(cost, card.EnergyCost.CostsX, change.Effect);
        modifiedCost = change.Apply(cost);
        return change.Effect != WesternEntryCostEffect.None && modifiedCost != cost;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!cardPlay.IsAutoPlay && cardPlay.Player == Owner && IsSoleDoctrine
            && _costQuotes.TryGetValue(cardPlay.Card, out CostQuote quote))
        {
            // Payment has finished. OnPlay may start automatic children, including
            // a replay of this same CardModel, before the parent's AfterCardPlayed.
            // Freeze only its receipt here; lawmaking still happens after manual play.
            _paidCostQuotes ??= new(ReferenceEqualityComparer.Instance);
            _paidCostQuotes.TryAdd(cardPlay, quote);
        }
        return Task.CompletedTask;
    }

    // Called only for the exact manually played tracked card and actual Exhaust result.
    protected virtual Task ResolveFlowRelease(PlayerChoiceContext context, CardPlay play) =>
        CardPileCmd.Draw(context, 1m, Owner);

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || !IsSoleDoctrine || Owner.PlayerCombatState is not { } state)
            return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        if (_nodePractice is { NodeId.Length: > 0 } node && node.Turn == state.TurnNumber)
            node.RecordPlay(state.TurnNumber, $"Node:{state.TurnNumber}:{node.Plays.Count}",
                CardId(cardPlay.Card), KindOf(cardPlay.Card), cardPlay.IsAutoPlay);

        // The card has normally left the hand by this callback. Keep the exact reference
        // captured before play instead of trying to recover a same-model copy from the hand.
        bool trackedCurrent = ReferenceEquals(cardPlay.Card, _currentCard);
        bool trackedPractice = ReferenceEquals(cardPlay.Card, _practiceCard);
        // PlayIndex/PlayCount describe replays within one play, not a unique play.
        // Reference gating rejects repeated callbacks; the saved sequence distinguishes
        // separate same-model instances and survives a payload restore for every entry.
        string playId = $"Entry:{state.TurnNumber}:{Practice.RecordedPlayIds.Count}";

        if (cardPlay.IsAutoPlay)
        {
            Practice.RecordAutomaticPlay(playId, trackedCurrent, trackedPractice);
            ClearPlayedTrackedCards(trackedCurrent, trackedPractice);
            _costQuotes.Clear();
            InvokeDisplayAmountChanged();
            return;
        }

        CostQuote quote = _paidCostQuotes is not null && _paidCostQuotes.Remove(cardPlay, out CostQuote paidQuote)
            ? paidQuote
            : _costQuotes.GetValueOrDefault(cardPlay.Card,
                new(cardPlay.Resources.EnergyValue, cardPlay.Card.EnergyCost.CostsX, WesternEntryCostEffect.None));
        Creature? target = cardPlay.Target;
        bool isSingleLivingEnemyTarget = cardPlay.Card.TargetType == TargetType.AnyEnemy
            && target is { IsAlive: true, IsEnemy: true };
        WesternEntryPlayResolution resolution = Practice.RecordManualPlay(
            playId,
            CardId(cardPlay.Card),
            KindOf(cardPlay.Card),
            quote.CostBeforeThisRelic,
            quote.CostsX,
            trackedCurrent,
            trackedPractice,
            target?.CombatId,
            isSingleLivingEnemyTarget,
            quote.Effect,
            UseNamedCategory);

        ClearPlayedTrackedCards(trackedCurrent, trackedPractice);
        _costQuotes.Clear();
        InvokeDisplayAmountChanged();
        if (!resolution.Counted) return;

        bool flowReleasePrepared = ReferenceEquals(cardPlay.Card, _flowReleasePrepared)
            && cardPlay.ResultPile == PileType.Exhaust;
        if (trackedCurrent) _flowReleasePrepared = null;
        if (resolution.DrawOne && flowReleasePrepared)
        {
            Flash();
            await ResolveFlowRelease(choiceContext, cardPlay);
        }

        if (resolution.ApplyEnemyStrength && Owner.Creature.CombatState is { } combatState)
        {
            Creature[] livingEnemies = combatState.Enemies.Where(enemy => enemy.IsAlive).ToArray();
            if (livingEnemies.Length > 0)
            {
                Flash();
                await PowerCmd.Apply<StrengthPower>(
                    choiceContext,
                    livingEnemies,
                    1m,
                    Owner.Creature,
                    cardPlay.Card);
            }
        }
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || !IsSoleDoctrine || Owner.PlayerCombatState is not { } combatState) return;

        if (ProblemId is WesternEntryPracticeState.KnowledgeAndDoubt
            or WesternEntryPracticeState.VirtueAndHappiness)
            await ResolveOpeningChoice(choiceContext, combatState);

        // Pay the node reward for the just-closed turn now that native energy has
        // reset and the draw step has run. TakeReward pays each close exactly once.
        if (_nodePractice is { } node && node.Turn > 0)
        {
            WesternPracticeReward reward = node.TakeReward(node.Turn);
            if (reward != default)
            {
                if (reward.Energy > 0) await PlayerCmd.GainEnergy(reward.Energy, Owner);
                if (reward.Draw > 0) await CardPileCmd.Draw(choiceContext, reward.Draw, Owner);
                if (reward.Block > 0)
                    await CreatureCmd.GainBlock(Owner.Creature, reward.Block, ValueProp.Unpowered, cardPlay: null, fast: true);
                Flash();
                InvokeDisplayAmountChanged();
            }
        }

        if (ProblemId == WesternEntryPracticeState.SelfAndOther
            && Practice.OtherCombatId is uint otherCombatId)
        {
            Creature? other = Owner.Creature.CombatState?.Enemies
                .FirstOrDefault(enemy => enemy.CombatId == otherCombatId && enemy.IsAlive);
            if (other?.Monster is { } monster)
                Practice.ObserveOtherIntent(otherCombatId, monster.IntendsToAttack);
            else
                Practice.ForgetOther(otherCombatId);
            InvokeDisplayAmountChanged();
        }
    }

    public override Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || !IsSoleDoctrine || Owner.PlayerCombatState is not { } combatState)
            return Task.CompletedTask;

        ResolveTrackedCards();
        bool currentStillInHand = _currentCard is not null && combatState.Hand.Cards.Contains(_currentCard);
        bool practiceStillInHand = _practiceCard is not null && combatState.Hand.Cards.Contains(_practiceCard);
        WesternEntryRetainResolution resolution = Practice.ResolveRetains(currentStillInHand, practiceStillInHand);
        if (!resolution.Applied) return Task.CompletedTask;

        if (resolution.RetainCurrent && _currentCard is not null)
            CardCmd.ApplySingleTurnRetain(_currentCard);
        else
            _currentCard = null;

        if (resolution.RetainPractice && _practiceCard is not null)
            CardCmd.ApplySingleTurnRetain(_practiceCard);
        else
            _practiceCard = null;

        if (resolution.RetainCurrent || resolution.RetainPractice) Flash();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner.Creature)) return Task.CompletedTask;
        bool closedEntry = Practice.CloseTurn();
        // Node rewards are paid at the next player turn start, after native energy
        // reset and draw, so the energy is actually usable. Closing only records.
        bool closedNode = _nodePractice?.CloseTurn(_nodePractice.Turn) == true;
        if (closedEntry || closedNode) InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        Practice.EndCombat();
        _nodePractice?.EndCombatRun();
        ResetRuntimeTracking();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    private async Task ResolveOpeningChoice(
        PlayerChoiceContext choiceContext,
        PlayerCombatState combatState)
    {
        if (!Practice.TryBeginOpeningChoice()) return;

        IReadOnlyList<CardModel> eligible = ProblemId == WesternEntryPracticeState.VirtueAndHappiness
            ? combatState.Hand.Cards.Where(card => KindOf(card) is WesternPracticeCardKind.Attack or WesternPracticeCardKind.Skill).ToArray()
            : combatState.Hand.Cards.ToArray();
        int maximum = ProblemId == WesternEntryPracticeState.KnowledgeAndDoubt ? 2 : 1;
        string promptKey = ProblemId == WesternEntryPracticeState.KnowledgeAndDoubt
            ? "SOCRATES_QUESTION_CUP.selection_prompt"
            : "SOCRATES_BALANCE_WEIGHT.selection_prompt";

        try
        {
            CardModel[] selected = eligible.Count == 0
                ? []
                : (await CardSelectCmd.FromSimpleGrid(
                    choiceContext,
                    eligible,
                    Owner,
                    new CardSelectorPrefs(new LocString("relics", promptKey), 0, maximum)
                    {
                        Cancelable = true,
                        RequireManualConfirmation = true,
                        ShouldGlowGold = _ => true,
                    })).Take(maximum).ToArray();

            if (!Practice.TryCommitOpeningChoice(selected.Select(CardId)))
            {
                Practice.FailOpeningChoice();
                return;
            }

            if (ProblemId == WesternEntryPracticeState.KnowledgeAndDoubt && selected.Length > 0)
            {
                await CardPileCmd.Add(selected, PileType.Draw, CardPilePosition.Bottom, this);
                await CardPileCmd.Draw(choiceContext, selected.Length, Owner);
            }
            else if (ProblemId == WesternEntryPracticeState.VirtueAndHappiness)
            {
                _practiceCard = selected.SingleOrDefault();
            }

            if (Practice.TryCompleteOpeningChoice() && ProblemId == WesternEntryPracticeState.VirtueAndHappiness)
                RecordDiogenesPracticeObservation(eligible.Count, selected.Length);
            if (selected.Length > 0) Flash();
        }
        catch
        {
            Practice.FailOpeningChoice();
            throw;
        }
        finally
        {
            InvokeDisplayAmountChanged();
        }
    }

    private void RecordDiogenesPracticeObservation(int eligibleCount, int selectedCount)
    {
        if (eligibleCount == 0 || RunManager.Instance.DebugOnlyGetState() is not { } run
            || run.CurrentActIndex > 1 || run.CurrentRoom is not CombatRoom { Id: int roomId }
            || run.Players.Count != 1 || !ReferenceEquals(run.Players[0], Owner)
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.CurrentDoctrine?.ThinkerId != SocratesVirtueUpstreamRecord.SocratesThinkerId
            || shared.WesternJourney?.CurrentNodeId != SocratesVirtueUpstreamRecord.VirtueRouteNodeId)
            return;

        shared.DiogenesPractice ??= new DiogenesPracticeLedger();
        shared.DiogenesPractice.TryRecord(run.CurrentActIndex, roomId, eligibleCount, selectedCount);
    }

    private void ResolveTrackedCards()
    {
        bool allowRestore = _restoreTrackedCards;
        _currentCard = ResolveTrackedCard(_currentCard, Practice.CurrentCardModelId, allowRestore,
            allowPlayPile: ProblemId == WesternEntryPracticeState.BeingAndChange);
        if (ProblemId == WesternEntryPracticeState.BeingAndChange && _currentCard is null
            && Practice.CurrentCardModelId.Length > 0)
            Practice.ObserveTrackedCardDeparture(true, false);
        _practiceCard = ResolveTrackedCard(_practiceCard, Practice.PracticeCardModelId, allowRestore,
            allowPlayPile: true);
        _restoreTrackedCards = false;
    }

    private CardModel? ResolveTrackedCard(CardModel? tracked, string cardModelId, bool allowRestore,
        bool allowPlayPile = false)
    {
        if (Owner.PlayerCombatState is not { } combatState || string.IsNullOrWhiteSpace(cardModelId))
            return null;
        if (tracked is not null)
            return (combatState.Hand.Cards.Contains(tracked)
                    || (allowPlayPile && tracked.Owner == Owner && tracked.Pile?.Type == PileType.Play))
                && CardId(tracked) == cardModelId
                ? tracked
                : null;
        if (!allowRestore) return null;

        CardModel[] matches = combatState.Hand.Cards.Where(card => CardId(card) == cardModelId).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    private void ClearPlayedTrackedCards(bool trackedCurrent, bool trackedPractice)
    {
        if (trackedCurrent) _currentCard = null;
        if (trackedPractice) _practiceCard = null;
    }

    private void ResetRuntimeTracking(bool restoreTrackedCards = false)
    {
        _callbacks = null;
        _currentCard = null;
        _practiceCard = null;
        _flowReleasePrepared = null;
        _restoreTrackedCards = restoreTrackedCards;
        _costQuotes.Clear();
        _paidCostQuotes = null;
    }

    private static string CardId(CardModel card) => card.Id.ToString();

    private static WesternPracticeCardKind KindOf(CardModel card) => card.Type switch
    {
        CardType.Attack => WesternPracticeCardKind.Attack,
        CardType.Skill => WesternPracticeCardKind.Skill,
        CardType.Power => WesternPracticeCardKind.Power,
        _ => WesternPracticeCardKind.Other,
    };
}
