using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

/// <summary>
/// Benjamin's independent second-act question after Foucault's fixed room.
/// Supports both legacy 1-page perspective and ENC-234 redesigned 4-page event.
/// </summary>
public sealed class BenjaminHistory : EventModel
{
    private const string LocalizationRoot = "FOUCAULT_POWER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.BENJAMIN.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[] { L10NLookup($"{LocalizationRoot}.pages.BENJAMIN.options.LEAVE") };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("BenjaminHistory cannot restore its saved event state.");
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
                Block("BenjaminHistory run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("BenjaminHistory saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("BenjaminHistory entry persistence is unknown.");
                return;
            }
            if (state.IsRedesigned && state.PendingAction != BenjaminHistoryAction.None)
            {
                if (!await CommitPendingAsync(state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared))
                {
                    Block("The saved BenjaminHistory choice remains blocked for recovery.");
                    return;
                }
            }
            if (state.GrantsSplicedNegative && !await EnsureSplicedNegativeGrantedAsync())
            {
                Block("BenjaminHistory could not verify Spliced Negative replacement on resume.");
                return;
            }
            if (state.GrantsRandomPotion && !await EnsureRandomPotionGrantedAsync(run, shared, state))
                return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"BenjaminHistory entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(BenjaminHistoryState expectedState, string expectedInstanceId,
        BenjaminHistoryStage expectedStage, int expectedActionCount, BenjaminHistoryAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("BenjaminHistory run state is unavailable.");
                return;
            }
            if (shared.BenjaminHistory is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Closed) return;

            if (!state.IsRedesigned)
            {
                _ready = false;
                state.Closed = true;
                if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
                {
                    Block("BenjaminHistory leave persistence is unknown.");
                    return;
                }
                if (IsActiveRoom(run)) ShowConfirmedState(state);
                return;
            }

            if (state.Stage != expectedStage || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != BenjaminHistoryAction.None
                || !BenjaminHistoryFlow.TryPrepare(state, action)) return;

            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"BenjaminHistory prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(state))
            {
                Block($"BenjaminHistory choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"BenjaminHistory committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsRandomPotion && !await EnsureRandomPotionGrantedAsync(run, shared, state))
                return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"BenjaminHistory choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(BenjaminHistoryState state)
    {
        bool grantsNegative = state.PendingAction == BenjaminHistoryAction.ConfirmSplicedNegative;
        BenjaminHistoryFlow.Apply(state, state.PendingAction);
        if (grantsNegative && !await EnsureSplicedNegativeGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureSplicedNegativeGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<BenjaminSplicedNegative>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<FoucaultPeephole>())
            ?? Owner.GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        BenjaminSplicedNegative neg = (BenjaminSplicedNegative)ModelDb.Relic<BenjaminSplicedNegative>().ToMutable();
        await RelicCmd.Obtain(neg, Owner);
        return Owner.GetRelicById(ModelDb.GetId<BenjaminSplicedNegative>()) is not null;
    }

    private async Task<bool> EnsureRandomPotionGrantedAsync(RunState run, PhilosophyRunState shared, BenjaminHistoryState state)
    {
        if (state.PotionRewardApplied || Owner is null) return true;
        try
        {
            PotionModel potion = PotionFactory.CreateRandomPotionOutOfCombat(Owner, run.Rng.Niche).ToMutable();
            await PotionCmd.TryToProcure(potion, Owner);
        }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] BenjaminHistory potion reward failed: {exception}");
        }
        state.PotionRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.BenjaminHistory is not { } state) return false;
        return RouteEventMapBoundary.IsActiveEvent(run, this, state.ActIndex - 1);
    }

    private void ShowConfirmedState(BenjaminHistoryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(BenjaminHistoryState state)
    {
        string instanceId = state.InstanceId;
        BenjaminHistoryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string pageKey = BenjaminHistoryFlow.DescriptionKey(state);
        return BenjaminHistoryFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{pageKey}.options.{BenjaminHistoryFlow.ActionKey(action)}",
                action == BenjaminHistoryAction.ConfirmSplicedNegative
                    ? HoverTipFactory.FromRelic<BenjaminSplicedNegative>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private BenjaminHistoryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.BenjaminHistory is { } state
            && state.InstanceId == $"BENJAMIN_HISTORY:{run.Rng.Seed}:{state.ActIndex}"
            && state.IsUsable()) return state;
        return null;
    }

    private void Block(string reason)
    {
        _ready = false; _blocked = true;
        if (Owner?.RunState is RunState run && IsActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(BenjaminHistoryState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{BenjaminHistoryFlow.DescriptionKey(state)}.description");
}
