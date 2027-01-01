using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class HobbesAuthorizedSovereignty : EventModel
{
    private const string LocalizationRoot = "HOBBES_AUTHORIZED_SOVEREIGNTY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.THREE_NIGHT_TORCHES.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.THREE_NIGHT_TORCHES.options.UNIFY_EAST_BELL"),
            L10NLookup($"{LocalizationRoot}.pages.THREE_NIGHT_TORCHES.options.MERGE_NIGHT_LEDGERS"),
            L10NLookup($"{LocalizationRoot}.pages.THREE_NIGHT_TORCHES.options.KEEP_THREE_BELLS"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HobbesAuthorizedSovereignty cannot restore its saved event state.");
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
                Block("HobbesAuthorizedSovereignty run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HobbesAuthorizedSovereignty saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HobbesAuthorizedSovereignty entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != HobbesSovereigntyAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HobbesAuthorizedSovereignty choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsMasterKey && !await EnsureMasterKeyGrantedAsync())
            {
                Block("HobbesAuthorizedSovereignty could not verify Master Key replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"HobbesAuthorizedSovereignty entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(HobbesAuthorizedSovereigntyState expectedState, string expectedInstanceId,
        HobbesSovereigntyStage expectedStage, int expectedActionCount, HobbesSovereigntyAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HobbesAuthorizedSovereignty run state is unavailable.");
                return;
            }
            if (shared.HobbesAuthorizedSovereignty is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HobbesSovereigntyAction.None || state.Closed
                || !HobbesAuthorizedSovereigntyFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HobbesAuthorizedSovereignty prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HobbesAuthorizedSovereignty choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HobbesAuthorizedSovereignty committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"HobbesAuthorizedSovereignty choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HobbesAuthorizedSovereigntyState state)
    {
        if (!CommitPending(shared, state)) return false;
        if (state.GrantsMasterKey && !await EnsureMasterKeyGrantedAsync()) return false;
        return true;
    }

    private async Task<bool> EnsureMasterKeyGrantedAsync()
    {
        if (Owner is null) return false;
        AristotleRotationLedger? ledger = Owner.Relics.OfType<AristotleRotationLedger>().FirstOrDefault();
        if (Owner.Relics.OfType<HobbesNightWatchMasterKey>().Any())
        {
            if (ledger is not null)
                await RelicCmd.Remove(ledger);
            return true;
        }
        if (ledger is not null)
            await RelicCmd.Remove(ledger);
        await RelicCmd.Obtain<HobbesNightWatchMasterKey>(Owner);
        return Owner.Relics.OfType<HobbesNightWatchMasterKey>().Any();
    }

    private static bool CommitPending(PhilosophyRunState shared, HobbesAuthorizedSovereigntyState state) =>
        ReferenceEquals(shared.HobbesAuthorizedSovereignty, state) && shared.WesternJourney is { } journey
        && HobbesAuthorizedSovereigntyFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(HobbesAuthorizedSovereigntyState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HobbesAuthorizedSovereigntyState state)
    {
        string instanceId = state.InstanceId;
        HobbesSovereigntyStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return HobbesAuthorizedSovereigntyFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{HobbesAuthorizedSovereigntyFlow.StageKey(stage)}.options.{HobbesAuthorizedSovereigntyFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(HobbesSovereigntyAction action)
    {
        if (action == HobbesSovereigntyAction.ConfirmUnifiedSovereignty)
            return HoverTipFactory.FromRelicExcludingItself<HobbesNightWatchMasterKey>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private HobbesAuthorizedSovereigntyState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HobbesAuthorizedSovereignty is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && HobbesAuthorizedSovereigntyFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(HobbesAuthorizedSovereigntyState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{HobbesAuthorizedSovereigntyFlow.DescriptionKey(state)}.description");
}
