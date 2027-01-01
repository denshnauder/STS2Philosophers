using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class AugustinePromise : EventModel
{
    private const string LocalizationRoot = "AUGUSTINE_PROMISE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.BARBICAN_OATH.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.BARBICAN_OATH.options.STAMP_PUBLIC_GUARANTEE"),
            L10NLookup($"{LocalizationRoot}.pages.BARBICAN_OATH.options.JOIN_BARBICAN_LABOR"),
            L10NLookup($"{LocalizationRoot}.pages.BARBICAN_OATH.options.SHELVE_OLD_LEDGER"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("AugustinePromise cannot restore its saved event state.");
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
                Block("AugustinePromise run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AugustinePromise saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AugustinePromise entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AugustinePromiseAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AugustinePromise choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsWax && !await EnsurePromiseWaxGrantedAsync())
            {
                Block("AugustinePromise could not verify Promise Wax replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AugustinePromise entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(AugustinePromiseState expectedState, string expectedInstanceId,
        AugustinePromiseStage expectedStage, int expectedActionCount, AugustinePromiseAction action)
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
                Block("AugustinePromise run state is unavailable.");
                return;
            }
            if (shared.AugustinePromise is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AugustinePromiseAction.None || state.Closed
                || !AugustinePromiseFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AugustinePromise prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"AugustinePromise choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AugustinePromise committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AugustinePromise choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, AugustinePromiseState state)
    {
        if (!CommitPending(shared, state)) return false;
        if (state.GrantsWax && !await EnsurePromiseWaxGrantedAsync()) return false;
        return true;
    }

    private async Task<bool> EnsurePromiseWaxGrantedAsync()
    {
        if (Owner is null) return false;
        PlatoCivicSeal? seal = Owner.Relics.OfType<PlatoCivicSeal>().FirstOrDefault();
        if (Owner.Relics.OfType<AugustinePromiseWax>().Any())
        {
            if (seal is not null)
                await RelicCmd.Remove(seal);
            return true;
        }
        if (seal is not null)
            await RelicCmd.Remove(seal);
        await RelicCmd.Obtain<AugustinePromiseWax>(Owner);
        return Owner.Relics.OfType<AugustinePromiseWax>().Any();
    }

    private static bool CommitPending(PhilosophyRunState shared, AugustinePromiseState state) =>
        ReferenceEquals(shared.AugustinePromise, state) && shared.WesternJourney is { } journey
        && AugustinePromiseFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(AugustinePromiseState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AugustinePromiseState state)
    {
        string instanceId = state.InstanceId;
        AugustinePromiseStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return AugustinePromiseFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{AugustinePromiseFlow.StageKey(stage)}.options.{AugustinePromiseFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(AugustinePromiseAction action)
    {
        if (action == AugustinePromiseAction.ConfirmPublicGuarantee)
            return HoverTipFactory.FromRelicExcludingItself<AugustinePromiseWax>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private AugustinePromiseState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AugustinePromise is { } state
            && shared.WesternJourney is { } journey
            && AugustinePromiseFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AugustinePromiseState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{AugustinePromiseFlow.DescriptionKey(state)}.description");
}
