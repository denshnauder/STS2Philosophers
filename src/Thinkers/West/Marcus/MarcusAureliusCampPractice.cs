using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class MarcusAureliusCampPractice : EventModel
{
    private const string LocalizationRoot = "MARCUS_AURELIUS_CAMP_PRACTICE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(MarcusAureliusCampPracticeStage.CampComplaint);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.CAMP_COMPLAINT.options.ASK_AND_REPAIR_BRAZIER"),
            L10NLookup($"{LocalizationRoot}.pages.CAMP_COMPLAINT.options.LOG_AND_REPLACE"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("MarcusAureliusCampPractice cannot restore its saved event state.");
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
                Block("MarcusAureliusCampPractice run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("MarcusAureliusCampPractice saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("MarcusAureliusCampPractice entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != MarcusAureliusCampPracticeAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved MarcusAureliusCampPractice choice remains blocked for recovery.");
                return;
            }
            if (state.JournalGranted && !await EnsureCampaignJournalGrantedAsync())
            {
                Block("MarcusAureliusCampPractice could not verify Campaign Journal replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"MarcusAureliusCampPractice entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(MarcusAureliusCampPracticeState expectedState, string expectedInstanceId,
        MarcusAureliusCampPracticeStage expectedStage, int expectedActionCount, MarcusAureliusCampPracticeAction action)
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
                Block("MarcusAureliusCampPractice run state is unavailable.");
                return;
            }
            if (shared.MarcusAureliusCampPractice is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != MarcusAureliusCampPracticeAction.None || state.Closed
                || !MarcusAureliusCampPracticeFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MarcusAureliusCampPractice prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"MarcusAureliusCampPractice choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MarcusAureliusCampPractice committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"MarcusAureliusCampPractice choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, MarcusAureliusCampPracticeState state)
    {
        if (!ReferenceEquals(shared.MarcusAureliusCampPractice, state)) return false;
        if (state.IsRedesigned)
        {
            if (shared.ZenoCivicChallenge is not { } zeno) return false;
            MarcusAureliusCampPracticeAction action = state.PendingAction;
            if (!MarcusAureliusCampPracticeFlow.TryCommitPendingRedesigned(state, zeno)) return false;
            if (action == MarcusAureliusCampPracticeAction.KeepDuty
                && !await EnsureCampaignJournalGrantedAsync())
                return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureCampaignJournalGrantedAsync()
    {
        if (Owner is null) return false;
        ZenoBoltSubKey? subKey = Owner.Relics.OfType<ZenoBoltSubKey>().FirstOrDefault();
        if (Owner.Relics.OfType<MarcusCampaignJournal>().Any())
        {
            if (subKey is not null)
                await RelicCmd.Remove(subKey);
            return true;
        }
        if (subKey is not null)
            await RelicCmd.Remove(subKey);
        await RelicCmd.Obtain<MarcusCampaignJournal>(Owner);
        return Owner.Relics.OfType<MarcusCampaignJournal>().Any();
    }

    private static bool CommitPending(PhilosophyRunState shared, MarcusAureliusCampPracticeState state) =>
        ReferenceEquals(shared.MarcusAureliusCampPractice, state) && shared.ZenoRoutePayload.State?.Route is { } route && shared.EpictetusGuidePractice is { } epictetus
        && MarcusAureliusCampPracticeFlow.TryCommitPending(state, route, epictetus);

    private bool IsActiveRoom(RunState run)
    {
        int expectedActIndex = PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MarcusAureliusCampPractice?.IsRedesigned == true
            ? 1
            : 2;
        return RouteEventMapBoundary.IsActiveEvent(run, this, expectedActIndex);
    }

    private void ShowConfirmedState(MarcusAureliusCampPracticeState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(MarcusAureliusCampPracticeState state)
    {
        string instanceId = state.InstanceId;
        MarcusAureliusCampPracticeStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return MarcusAureliusCampPracticeFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{MarcusAureliusCampPracticeFlow.StageKey(stage)}.options.{MarcusAureliusCampPracticeFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(MarcusAureliusCampPracticeAction action)
    {
        if (action == MarcusAureliusCampPracticeAction.KeepDuty)
            return HoverTipFactory.FromRelicExcludingItself<MarcusCampaignJournal>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private MarcusAureliusCampPracticeState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MarcusAureliusCampPractice is { } state)
        {
            if (state.IsRedesigned)
            {
                if (shared.ZenoCivicChallenge is { } zeno
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2"
                    && MarcusAureliusCampPracticeFlow.IsRedesignedConsistent(state, zeno))
                    return state;
                return null;
            }
            if (shared.ZenoRoutePayload.State?.Route is { } route && shared.EpictetusGuidePractice is { } epictetus
                && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1"
                && MarcusAureliusCampPracticeFlow.IsRouteConsistent(state, route, epictetus))
                return state;
        }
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(MarcusAureliusCampPracticeStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{MarcusAureliusCampPracticeFlow.StageKey(stage)}.description");
}
