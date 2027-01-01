using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class AnaximanderOriginInquiry : EventModel
{
    private const string LocalizationRoot = "ANAXIMANDER_ORIGIN_INQUIRY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(AnaximanderOriginInquiryStage.Invitation);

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
            Block("AnaximanderOriginInquiry cannot restore its saved event state.");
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
                Block("AnaximanderOriginInquiry run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AnaximanderOriginInquiry saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AnaximanderOriginInquiry entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AnaximanderOriginInquiryAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AnaximanderOriginInquiry choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsUnmarkedBeaker && !await EnsureUnmarkedBeakerGrantedAsync())
            {
                Block("AnaximanderOriginInquiry could not verify Unmarked Beaker grant on resume.");
                return;
            }
            if (state.NeedsHealReward && !await EnsureHealAppliedAsync(run, shared, state))
            {
                Block("AnaximanderOriginInquiry could not apply heal reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AnaximanderOriginInquiry entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(AnaximanderOriginInquiryState expectedState, string expectedInstanceId,
        AnaximanderOriginInquiryStage expectedStage, int expectedActionCount, AnaximanderOriginInquiryAction action)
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
                Block("AnaximanderOriginInquiry run state is unavailable.");
                return;
            }
            if (shared.AnaximanderOriginInquiry is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AnaximanderOriginInquiryAction.None || state.Closed
                || !AnaximanderOriginInquiryFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnaximanderOriginInquiry prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"AnaximanderOriginInquiry choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnaximanderOriginInquiry committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AnaximanderOriginInquiry choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, AnaximanderOriginInquiryState state)
    {
        if (!ReferenceEquals(shared.AnaximanderOriginInquiry, state)) return false;
        if (state.IsRedesigned)
        {
            if (!AnaximanderOriginInquiryFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsUnmarkedBeaker && !await EnsureUnmarkedBeakerGrantedAsync()) return false;
            if (state.NeedsHealReward && !await EnsureHealAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureUnmarkedBeakerGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<AnaximanderUnmarkedBeaker>().Any())
        {
            foreach (RelicModel old in Owner.Relics.Where(r => r is HeraclitusLyre or SpinozaGrindingFrame).ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.Where(r => r is HeraclitusLyre or SpinozaGrindingFrame).ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<AnaximanderUnmarkedBeaker>(Owner);
        return Owner.Relics.OfType<AnaximanderUnmarkedBeaker>().Any();
    }

    private async Task<bool> EnsureHealAppliedAsync(RunState run, PhilosophyRunState shared, AnaximanderOriginInquiryState state)
    {
        if (state.HealApplied || Owner is null) return true;
        await CreatureCmd.Heal(Owner.Creature, 12m);
        state.HealApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, AnaximanderOriginInquiryState state) =>
        ReferenceEquals(shared.AnaximanderOriginInquiry, state) && shared.WesternJourney is { } journey
        && AnaximanderOriginInquiryFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(AnaximanderOriginInquiryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AnaximanderOriginInquiryState state)
    {
        string instanceId = state.InstanceId;
        AnaximanderOriginInquiryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return AnaximanderOriginInquiryFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{AnaximanderOriginInquiryFlow.StageKey(stage)}.options.{AnaximanderOriginInquiryFlow.ActionKey(action)}",
                action == AnaximanderOriginInquiryAction.TakeUnmarkedBeaker
                    ? HoverTipFactory.FromRelicExcludingItself<AnaximanderUnmarkedBeaker>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private AnaximanderOriginInquiryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AnaximanderOriginInquiry is { } state && state.IsUsable()) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AnaximanderOriginInquiryStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{AnaximanderOriginInquiryFlow.StageKey(stage)}.description");
}
