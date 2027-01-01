using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class SextusOpposedAppearances : EventModel
{
    private const string LocalizationRoot = "SEXTUS_OPPOSED_APPEARANCES";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(SextusAppearancesStage.Invitation);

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
            Block("SextusOpposedAppearances cannot restore its saved event state.");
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
                Block("SextusOpposedAppearances run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("SextusOpposedAppearances saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("SextusOpposedAppearances entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != SextusAppearancesAction.None
                && (!CommitPending(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved SextusOpposedAppearances choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsSuspendedScale && !await EnsureSuspendedScaleGrantedAsync())
            {
                Block("SextusOpposedAppearances could not verify Suspended Scale grant on resume.");
                return;
            }
            if (state.NeedsPotionReward && !state.PotionRewardApplied
                && !await ApplyPotionRewardAsync(run, shared, state))
            {
                Block("SextusOpposedAppearances could not apply potion reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"SextusOpposedAppearances entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(SextusOpposedAppearancesState expectedState, string expectedInstanceId,
        SextusAppearancesStage expectedStage, int expectedActionCount, SextusAppearancesAction action)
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
                Block("SextusOpposedAppearances run state is unavailable.");
                return;
            }
            if (shared.SextusOpposedAppearances is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != SextusAppearancesAction.None || state.Closed
                || !SextusOpposedAppearancesFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SextusOpposedAppearances prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"SextusOpposedAppearances choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SextusOpposedAppearances committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsSuspendedScale && !await EnsureSuspendedScaleGrantedAsync())
            {
                Block("SextusOpposedAppearances could not grant Suspended Scale.");
                return;
            }
            if (state.NeedsPotionReward && !state.PotionRewardApplied
                && !await ApplyPotionRewardAsync(run, shared, state))
            {
                Block("SextusOpposedAppearances could not apply potion reward.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"SextusOpposedAppearances choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private static bool CommitPending(PhilosophyRunState shared, SextusOpposedAppearancesState state) =>
        ReferenceEquals(shared.SextusOpposedAppearances, state) && SextusOpposedAppearancesFlow.TryCommitPending(state);

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 0);

    private void ShowConfirmedState(SextusOpposedAppearancesState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(SextusOpposedAppearancesState state)
    {
        string instanceId = state.InstanceId;
        SextusAppearancesStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return SextusOpposedAppearancesFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{SextusOpposedAppearancesFlow.StageKey(stage)}.options.{SextusOpposedAppearancesFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(SextusAppearancesAction action)
    {
        if (action == SextusAppearancesAction.AcceptSuspendedScale)
        {
            try { return HoverTipFactory.FromRelic<SextusSuspendedScale>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureSuspendedScaleGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<SextusSuspendedScale>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<SocratesQuestionCup>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<SextusSuspendedScale>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<SextusSuspendedScale>()) is not null;
    }

    private async Task<bool> ApplyPotionRewardAsync(RunState run, PhilosophyRunState shared,
        SextusOpposedAppearancesState state)
    {
        if (state.PotionRewardApplied || Owner is null) return true;
        try
        {
            PotionModel potion = PotionFactory.CreateRandomPotionOutOfCombat(Owner, run.Rng.Niche).ToMutable();
            await PotionCmd.TryToProcure(potion, Owner);
        }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] SextusOpposedAppearances potion reward failed: {exception}");
        }
        state.PotionRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private SextusOpposedAppearancesState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SextusOpposedAppearances is { } state && state.IsUsable()) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(SextusAppearancesStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{SextusOpposedAppearancesFlow.StageKey(stage)}.description");
}
