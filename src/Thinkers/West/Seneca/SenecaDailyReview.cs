using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class SenecaDailyReview : EventModel
{
    private const string LocalizationRoot = "SENECA_DAILY_REVIEW";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(SenecaDailyReviewStage.Invitation);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.BEGIN"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("SenecaDailyReview cannot restore its saved event state.");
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
                Block("SenecaDailyReview run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("SenecaDailyReview saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("SenecaDailyReview entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != SenecaDailyReviewAction.None
                && (!CommitPending(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved SenecaDailyReview choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsEveningTablet && !await EnsureEveningTabletGrantedAsync())
            {
                Block("SenecaDailyReview could not verify Evening Tablet grant on resume.");
                return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("SenecaDailyReview could not apply upgrade reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"SenecaDailyReview entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(SenecaDailyReviewState expectedState, string expectedInstanceId,
        SenecaDailyReviewStage expectedStage, int expectedActionCount, SenecaDailyReviewAction action)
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
                Block("SenecaDailyReview run state is unavailable.");
                return;
            }
            if (shared.SenecaDailyReview is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != SenecaDailyReviewAction.None || state.Closed
                || !SenecaDailyReviewFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SenecaDailyReview prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"SenecaDailyReview choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SenecaDailyReview committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsEveningTablet && !await EnsureEveningTabletGrantedAsync())
            {
                Block("SenecaDailyReview could not grant Evening Tablet.");
                return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("SenecaDailyReview could not apply upgrade reward.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"SenecaDailyReview choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private static bool CommitPending(PhilosophyRunState shared, SenecaDailyReviewState state)
    {
        if (!ReferenceEquals(shared.SenecaDailyReview, state)) return false;
        if (state.IsRedesigned) return SenecaDailyReviewFlow.TryCommitRedesignedPending(state);
        return shared.ZenoRoutePayload.State?.Route is { } route && shared.DiogenesStaySwitchEntry is { } entry
            && SenecaDailyReviewFlow.TryCommitPending(state, route, entry);
    }

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(SenecaDailyReviewState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(SenecaDailyReviewState state)
    {
        string instanceId = state.InstanceId;
        SenecaDailyReviewStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return SenecaDailyReviewFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{SenecaDailyReviewFlow.StageKey(stage)}.options.{SenecaDailyReviewFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(SenecaDailyReviewAction action)
    {
        if (action == SenecaDailyReviewAction.AcceptEveningTablet)
        {
            try { return HoverTipFactory.FromRelic<SenecaEveningTablet>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureEveningTabletGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<SenecaEveningTablet>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<ZenoBoltSubKey>())
            ?? Owner.GetRelicById(ModelDb.GetId<DiogenesEmptyPack>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<SenecaEveningTablet>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<SenecaEveningTablet>()) is not null;
    }

    private async Task<bool> ApplyUpgradeRewardAsync(RunState run, PhilosophyRunState shared,
        SenecaDailyReviewState state)
    {
        if (Owner is null) return false;
        if (state.UpgradeRewardApplied) return true;
        if (Owner.Deck.Cards.Any(c => c.IsUpgradable))
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
            IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (CardModel card in selected) CardCmd.Upgrade(card);
        }
        state.UpgradeRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private SenecaDailyReviewState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SenecaDailyReview is { } state)
        {
            if (state.IsRedesigned && state.IsUsable()
                && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3")
                return state;
            if (shared.ZenoRoutePayload.State?.Route is { } route && shared.DiogenesStaySwitchEntry is { } entry
                && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1"
                && SenecaDailyReviewFlow.IsRouteConsistent(state, route, entry))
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(SenecaDailyReviewStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{SenecaDailyReviewFlow.StageKey(stage)}.description");
}
