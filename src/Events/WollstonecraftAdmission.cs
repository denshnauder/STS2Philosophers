using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class WollstonecraftAdmission : EventModel
{
    private const string LocalizationRoot = "WOLLSTONECRAFT_ADMISSION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.COMPARE_RECORDS"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_ROUSSEAU"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("WollstonecraftAdmission cannot restore its saved event state.");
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
                Block("WollstonecraftAdmission run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("WollstonecraftAdmission saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("WollstonecraftAdmission entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != WollstonecraftAdmissionAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved WollstonecraftAdmission choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsCoSeatPass && !await EnsureCoSeatPassGrantedAsync())
            {
                Block("WollstonecraftAdmission could not verify Co-Seat Admission Pass replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"WollstonecraftAdmission entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(WollstonecraftAdmissionState expectedState, string expectedInstanceId,
        WollstonecraftAdmissionStage expectedStage, int expectedActionCount, WollstonecraftAdmissionAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("WollstonecraftAdmission run state is unavailable.");
                return;
            }
            if (shared.WollstonecraftAdmission is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != WollstonecraftAdmissionAction.None || state.Closed
                || !WollstonecraftAdmissionFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"WollstonecraftAdmission prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"WollstonecraftAdmission choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"WollstonecraftAdmission committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"WollstonecraftAdmission choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, WollstonecraftAdmissionState state)
    {
        if (!ReferenceEquals(shared.WollstonecraftAdmission, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsPass = state.IsRedesigned && state.PendingAction is
            WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass
            or WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass;
        if (!WollstonecraftAdmissionFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsPass && !await EnsureCoSeatPassGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureCoSeatPassGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<WollstonecraftCoSeatPass>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        WollstonecraftCoSeatPass pass = (WollstonecraftCoSeatPass)ModelDb.Relic<WollstonecraftCoSeatPass>().ToMutable();
        await RelicCmd.Obtain(pass, Owner);
        return Owner.GetRelicById(ModelDb.GetId<WollstonecraftCoSeatPass>()) is not null;
    }

    private static int ActiveActIndex(RunState run) =>
        PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) && shared?.WollstonecraftAdmission is { } state
            ? Math.Clamp(state.ActIndex, 1, 2) - 1 : 1;

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, ActiveActIndex(run));

    private void ShowConfirmedState(WollstonecraftAdmissionState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(WollstonecraftAdmissionState state)
    {
        string instanceId = state.InstanceId;
        WollstonecraftAdmissionStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return WollstonecraftAdmissionFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{WollstonecraftAdmissionFlow.StageKey(stage)}.options.{WollstonecraftAdmissionFlow.ActionKey(action)}",
                action is WollstonecraftAdmissionAction.ConfirmAct1CoSeatPass
                    or WollstonecraftAdmissionAction.ConfirmAct2UnifyCoSeatPass
                    ? HoverTipFactory.FromRelic<WollstonecraftCoSeatPass>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private WollstonecraftAdmissionState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.WollstonecraftAdmission is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && WollstonecraftAdmissionFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(WollstonecraftAdmissionState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{WollstonecraftAdmissionFlow.DescriptionKey(state)}.description");
}
