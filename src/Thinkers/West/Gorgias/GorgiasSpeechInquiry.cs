using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class GorgiasSpeechInquiry : EventModel
{
    private const string LocalizationRoot = "GORGIAS_SPEECH_INQUIRY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(GorgiasSpeechInquiryStage.Invitation);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ACCEPT_INVITATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE_INVITATION"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("GorgiasSpeechInquiry cannot restore its saved event state.");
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
                Block("GorgiasSpeechInquiry run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("GorgiasSpeechInquiry saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("GorgiasSpeechInquiry entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != GorgiasSpeechInquiryAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved GorgiasSpeechInquiry choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsWaxStamp && !await EnsureWaxStampGrantedAsync())
            {
                Block("GorgiasSpeechInquiry could not verify Wax Stamp replacement on resume.");
                return;
            }
            if (state.GrantsFactHeal && !state.FactHealGranted)
            {
                await EnsureFactHealGrantedAsync(state);
                await RouteEventMapBoundary.PersistEventAsync(run, shared);
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"GorgiasSpeechInquiry entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(GorgiasSpeechInquiryState expectedState, string expectedInstanceId,
        GorgiasSpeechInquiryStage expectedStage, int expectedActionCount, GorgiasSpeechInquiryAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("GorgiasSpeechInquiry run state is unavailable.");
                return;
            }
            if (shared.GorgiasSpeechInquiry is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != GorgiasSpeechInquiryAction.None || state.Closed
                || !GorgiasSpeechInquiryFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"GorgiasSpeechInquiry prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"GorgiasSpeechInquiry choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"GorgiasSpeechInquiry committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"GorgiasSpeechInquiry choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, GorgiasSpeechInquiryState state)
    {
        if (!ReferenceEquals(shared.GorgiasSpeechInquiry, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsWaxStamp = state.IsRedesigned && state.PendingAction == GorgiasSpeechInquiryAction.SaveBoundaryRecord;
        bool grantsHeal = state.IsRedesigned && state.PendingAction == GorgiasSpeechInquiryAction.ConfirmFactHeal;
        if (!GorgiasSpeechInquiryFlow.TryCommitPending(state, journey))
            return false;
        if (grantsWaxStamp && !await EnsureWaxStampGrantedAsync())
            return false;
        if (grantsHeal)
            await EnsureFactHealGrantedAsync(state);
        return true;
    }

    private async Task<bool> EnsureWaxStampGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<GorgiasSealedWaxStamp>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        GorgiasSealedWaxStamp stamp = (GorgiasSealedWaxStamp)ModelDb.Relic<GorgiasSealedWaxStamp>().ToMutable();
        await RelicCmd.Obtain(stamp, Owner);
        return Owner.GetRelicById(ModelDb.GetId<GorgiasSealedWaxStamp>()) is not null;
    }

    private async Task EnsureFactHealGrantedAsync(GorgiasSpeechInquiryState state)
    {
        if (Owner is null || state.FactHealGranted) return;
        state.FactHealGranted = true;
        await CreatureCmd.Heal(Owner.Creature, GorgiasSpeechInquiryState.FactHealAmount);
    }

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 0);

    private void ShowConfirmedState(GorgiasSpeechInquiryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(GorgiasSpeechInquiryState state)
    {
        string instanceId = state.InstanceId;
        GorgiasSpeechInquiryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return GorgiasSpeechInquiryFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{GorgiasSpeechInquiryFlow.StageKey(stage)}.options.{GorgiasSpeechInquiryFlow.ActionKey(action)}",
                action == GorgiasSpeechInquiryAction.SaveBoundaryRecord
                    ? HoverTipFactory.FromRelic<GorgiasSealedWaxStamp>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private GorgiasSpeechInquiryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.GorgiasSpeechInquiry is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1"
            && GorgiasSpeechInquiryFlow.IsJourneyConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(GorgiasSpeechInquiryStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{GorgiasSpeechInquiryFlow.StageKey(stage)}.description");
}
