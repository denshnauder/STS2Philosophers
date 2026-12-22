using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class AquinasBridgeNotice : EventModel
{
    private const string LocalizationRoot = "AQUINAS_BRIDGE_NOTICE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.NIGHT_RAID_A.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.NIGHT_RAID_A.options.CHOOSE_PUBLIC_REVISION"),
            L10NLookup($"{LocalizationRoot}.pages.NIGHT_RAID_A.options.CHOOSE_ONE_TIME_EXCEPTION"),
            L10NLookup($"{LocalizationRoot}.pages.NIGHT_RAID_A.options.CHOOSE_DECLINE_REDESIGNED"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("AquinasBridgeNotice cannot restore its saved event state.");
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
                Block("AquinasBridgeNotice run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AquinasBridgeNotice saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AquinasBridgeNotice entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AquinasBridgeNoticeAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AquinasBridgeNotice choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsSideGateKey && !await EnsureSideGateKeyGrantedAsync(state.GrantedKeyVariant))
            {
                Block("AquinasBridgeNotice could not verify Side Gate Key replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AquinasBridgeNotice entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(AquinasBridgeNoticeState expectedState, string expectedInstanceId,
        AquinasBridgeNoticeStage expectedStage, int expectedActionCount, AquinasBridgeNoticeAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("AquinasBridgeNotice run state is unavailable.");
                return;
            }
            if (shared.AquinasBridgeNotice is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AquinasBridgeNoticeAction.None || state.Closed
                || !AquinasBridgeNoticeFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AquinasBridgeNotice prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"AquinasBridgeNotice choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AquinasBridgeNotice committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AquinasBridgeNotice choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, AquinasBridgeNoticeState state)
    {
        if (!CommitPending(shared, state)) return false;
        if (state.GrantsSideGateKey && !await EnsureSideGateKeyGrantedAsync(state.GrantedKeyVariant)) return false;
        return true;
    }

    private async Task<bool> EnsureSideGateKeyGrantedAsync(AquinasSideGateKeyVariant variant)
    {
        if (Owner is null) return false;
        string encoded = AquinasSideGateKeyState.EncodeVariant(variant);
        RelicModel? routeRelic = Owner.Relics.FirstOrDefault(r =>
            r is AristotleRotationLedger or AugustinePromiseWax or PlatoCivicSeal);
        if (Owner.Relics.OfType<AquinasSideGateKey>().FirstOrDefault() is { } existing)
        {
            existing.KeyVariantPayload = encoded;
            if (routeRelic is not null)
                await RelicCmd.Remove(routeRelic);
            return true;
        }
        if (routeRelic is not null)
            await RelicCmd.Remove(routeRelic);
        await RelicCmd.Obtain<AquinasSideGateKey>(Owner);
        if (Owner.Relics.OfType<AquinasSideGateKey>().FirstOrDefault() is { } obtained)
        {
            obtained.KeyVariantPayload = encoded;
            return true;
        }
        return false;
    }

    private static bool CommitPending(PhilosophyRunState shared, AquinasBridgeNoticeState state) =>
        ReferenceEquals(shared.AquinasBridgeNotice, state) && shared.WesternJourney is { } journey
        && AquinasBridgeNoticeFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(AquinasBridgeNoticeState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AquinasBridgeNoticeState state)
    {
        string instanceId = state.InstanceId;
        AquinasBridgeNoticeStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string pageKey = state.IsRedesigned
            ? AquinasBridgeNoticeFlow.DescriptionKey(state)
            : AquinasBridgeNoticeFlow.StageKey(stage);
        return AquinasBridgeNoticeFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{pageKey}.options.{AquinasBridgeNoticeFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(AquinasBridgeNoticeAction action)
    {
        if (action is AquinasBridgeNoticeAction.ConfirmPublicRevision or AquinasBridgeNoticeAction.ConfirmOneTimeException)
            return HoverTipFactory.FromRelicExcludingItself<AquinasSideGateKey>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private AquinasBridgeNoticeState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AquinasBridgeNotice is { } state
            && shared.WesternJourney is { } journey
            && AquinasBridgeNoticeFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AquinasBridgeNoticeState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{AquinasBridgeNoticeFlow.DescriptionKey(state)}.description");
}
