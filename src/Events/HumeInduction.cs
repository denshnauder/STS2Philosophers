using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class HumeInduction : EventModel
{
    private const string LocalizationRoot = "HUME_INDUCTION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.TEST_ONCE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.BUY_PASS"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_LOCKE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HumeInduction cannot restore its saved event state.");
            return;
        }
        SetEventState(PageDescription(state), LockedOptions());
    }

    public override Task AfterEventStarted() => ResumeAfterEntryAsync();

    private async Task ResumeAfterEntryAsync()
    {
        if (_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HumeInduction run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HumeInduction saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HumeInduction entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != HumeInductionAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HumeInduction choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsHumeLedger && !await EnsureHumeLedgerGrantedAsync(state.GrantedLedgerVariant))
            {
                Block("HumeInduction could not verify Route Ledger replacement on resume.");
                return;
            }
            if (!await ApplyRepairCostAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"HumeInduction entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(HumeInductionState expectedState, string expectedInstanceId,
        HumeInductionStage expectedStage, int expectedActionCount, HumeInductionAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HumeInduction run state is unavailable.");
                return;
            }
            if (action == HumeInductionAction.RepairFirst && !CanAffordRepair()) return;
            if (shared.HumeInduction is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HumeInductionAction.None || state.Closed
                || !HumeInductionFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HumeInduction prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HumeInduction choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HumeInduction committed choice persistence is unknown: {action}.");
                return;
            }
            if (!await ApplyRepairCostAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"HumeInduction choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HumeInductionState state)
    {
        if (!ReferenceEquals(shared.HumeInduction, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsLedger = state.IsRedesigned && state.PendingAction is HumeInductionAction.ConfirmAct2KnowledgeCondition
            or HumeInductionAction.ConfirmAct2AppearanceCondition
            or HumeInductionAction.ConfirmAct3LimitedInference
            or HumeInductionAction.ConfirmAct3EmpiricalBoundary;
        HumeRouteLedgerVariant variant = state.PendingAction switch
        {
            HumeInductionAction.ConfirmAct2AppearanceCondition => HumeRouteLedgerVariant.EmpiricalBoundaryWithBlock,
            HumeInductionAction.ConfirmAct3EmpiricalBoundary => HumeRouteLedgerVariant.EmpiricalBoundary,
            _ => HumeRouteLedgerVariant.LimitedInference,
        };
        if (!HumeInductionFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsLedger && !await EnsureHumeLedgerGrantedAsync(variant))
            return false;
        return true;
    }

    private async Task<bool> EnsureHumeLedgerGrantedAsync(HumeRouteLedgerVariant variant)
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<HumeRouteLedger>()) is HumeRouteLedger existing)
        {
            if (existing.ResolveVariant() != variant)
                existing.LedgerVariantPayload = HumeRouteLedgerState.EncodeVariant(variant);
            return true;
        }
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<LockeCargoLedger>())
            ?? Owner.GetRelicById(ModelDb.GetId<BerkeleySecondObserverSeal>())
            ?? Owner.GetRelicById(ModelDb.GetId<DescartesThinkingLens>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        HumeRouteLedger ledger = (HumeRouteLedger)ModelDb.Relic<HumeRouteLedger>().ToMutable();
        ledger.LedgerVariantPayload = HumeRouteLedgerState.EncodeVariant(variant);
        await RelicCmd.Obtain(ledger, Owner);
        return Owner.GetRelicById(ModelDb.GetId<HumeRouteLedger>()) is not null;
    }

    // The record says which act it belongs to: the authored act two room and the
    // act three room the boundary opens share this event body.
    private static int ActiveActIndex(RunState run) =>
        PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) && shared?.HumeInduction is { } state
            ? Math.Clamp(state.ActIndex, 1, 3) - 1 : 1;

    private bool IsActiveRoom(RunState run) =>
        RouteEventMapBoundary.IsActiveEvent(run, this, ActiveActIndex(run));

    private void ShowConfirmedState(HumeInductionState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HumeInductionState state)
    {
        string instanceId = state.InstanceId;
        HumeInductionStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string stageKey = HumeInductionFlow.StageKey(stage);
        if (state.ActIndex == 3 && (stage == HumeInductionStage.Invitation)) stageKey += "_FIXED";
        return HumeInductionFlow.Options(stage)
            .Where(action => action != HumeInductionAction.RepairFirst || CanAffordRepair())
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{stageKey}.options.{HumeInductionFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(HumeInductionAction action)
    {
        if (action is HumeInductionAction.ConfirmAct2KnowledgeCondition
            or HumeInductionAction.ConfirmAct2AppearanceCondition
            or HumeInductionAction.ConfirmAct3LimitedInference
            or HumeInductionAction.ConfirmAct3EmpiricalBoundary)
        {
            try { return HoverTipFactory.FromRelic<HumeRouteLedger>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private bool CanAffordRepair() =>
        Owner is { } owner && owner.Gold >= HumeInductionState.RepairFirstGoldCost;

    private async Task<bool> ApplyRepairCostAsync(RunState run, PhilosophyRunState shared,
        HumeInductionState state)
    {
        if (state.Stage != HumeInductionStage.ResultRepair) return true;
        EventGoldCostOutcome outcome = await EventGoldCostProtocol.ApplyAsync(
            state,
            () => Owner is null ? null : (decimal?)Owner.Gold,
            async () => await PlayerCmd.LoseGold(state.Cost, Owner!, GoldLossType.Spent),
            () => RouteEventMapBoundary.PersistEventAsync(run, shared));
        switch (outcome)
        {
            case EventGoldCostOutcome.OwnerUnavailable:
                Block("The Hume repair has no owner to charge.");
                return false;
            case EventGoldCostOutcome.PersistenceUnknown:
                Block("The Hume repair cost persistence is unknown.");
                return false;
            default:
                return true;
        }
    }

    private HumeInductionState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HumeInduction is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && HumeInductionFlow.IsRouteConsistent(state, journey)) return state;
        return null;
    }

    private void Block(string reason)
    {
        _ready = false;
        _blocked = true;
        if (Owner?.RunState is RunState run && IsActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(HumeInductionState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{HumeInductionFlow.DescriptionKey(state)}.description");
}
