using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class PlotinusCommonGround : EventModel
{
    private const string LocalizationRoot = "PLOTINUS_COMMON_GROUND";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(PlotinusGroundStage.Invitation);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ACCEPT_INVITATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE_INVITATION"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("PlotinusCommonGround cannot restore its saved event state.");
            return;
        }
        SetEventState(PageDescription(state.Stage), LockedOptions());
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
                Block("PlotinusCommonGround run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("PlotinusCommonGround saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("PlotinusCommonGround entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != PlotinusGroundAction.None
                && (!CommitPending(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved PlotinusCommonGround choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsLayeredPattern && !await EnsureLayeredPatternGrantedAsync())
            {
                Block("PlotinusCommonGround could not verify Layered Pattern grant on resume.");
                return;
            }
            if (state.NeedsMaxHpReward && !state.MaxHpRewardApplied
                && !await ApplyMaxHpRewardAsync(run, shared, state))
            {
                Block("PlotinusCommonGround could not apply Max HP reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"PlotinusCommonGround entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(PlotinusCommonGroundState expectedState, string expectedInstanceId,
        PlotinusGroundStage expectedStage, int expectedActionCount, PlotinusGroundAction action)
    {
        // Reject an obsolete button before acquiring a gate or touching native run state.
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("PlotinusCommonGround run state is unavailable.");
                return;
            }
            if (shared.PlotinusCommonGround is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != PlotinusGroundAction.None || state.Closed
                || !PlotinusCommonGroundFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"PlotinusCommonGround prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"PlotinusCommonGround choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"PlotinusCommonGround committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsLayeredPattern && !await EnsureLayeredPatternGrantedAsync())
            {
                Block("PlotinusCommonGround could not grant Layered Pattern.");
                return;
            }
            if (state.NeedsMaxHpReward && !state.MaxHpRewardApplied
                && !await ApplyMaxHpRewardAsync(run, shared, state))
            {
                Block("PlotinusCommonGround could not apply Max HP reward.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"PlotinusCommonGround choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private static bool CommitPending(PhilosophyRunState shared, PlotinusCommonGroundState state) =>
        ReferenceEquals(shared.PlotinusCommonGround, state) && shared.WesternJourney is { } journey
        && PlotinusCommonGroundFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(PlotinusCommonGroundState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(PlotinusCommonGroundState state)
    {
        string instanceId = state.InstanceId;
        PlotinusGroundStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return PlotinusCommonGroundFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{PlotinusCommonGroundFlow.StageKey(stage)}.options.{PlotinusCommonGroundFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(PlotinusGroundAction action)
    {
        if (action == PlotinusGroundAction.AcceptLayeredPattern)
        {
            try { return HoverTipFactory.FromRelic<PlotinusLayeredPattern>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureLayeredPatternGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<PlotinusLayeredPattern>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<EpicurusBreadKnife>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<PlotinusLayeredPattern>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<PlotinusLayeredPattern>()) is not null;
    }

    private async Task<bool> ApplyMaxHpRewardAsync(RunState run, PhilosophyRunState shared,
        PlotinusCommonGroundState state)
    {
        if (state.MaxHpRewardApplied || Owner is null) return true;
        await CreatureCmd.GainMaxHp(Owner.Creature, PlotinusCommonGroundState.KeepMaxHpReward);
        state.MaxHpRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private PlotinusCommonGroundState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.PlotinusCommonGround is { } state
            && shared.WesternJourney is { } journey
            && PlotinusCommonGroundFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(PlotinusGroundStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{PlotinusCommonGroundFlow.StageKey(stage)}.description");
}
