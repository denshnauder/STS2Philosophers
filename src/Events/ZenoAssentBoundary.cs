using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class ZenoAssentBoundary : EventModel, IZenoRouteEventSceneIdentity
{
    private const string LocalizationRoot = "ZENO_ASSENT_BOUNDARY";

    private string? _eventInstanceId;
    private IZenoAssentBoundaryStateHost? _stateHost;
    private ZenoRouteValidationCatalog? _catalog;
    private ZenoAssentPageView? _currentView;
    private int _redesignedResolving;
    private bool _redesignedReady;
    private bool _redesignedBlocked;

    ZenoRouteObservedEventKind IZenoRouteEventSceneIdentity.RouteEventKind =>
        ZenoRouteObservedEventKind.Zeno;

    string? IZenoRouteEventSceneIdentity.RouteEventInstanceId => _eventInstanceId;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.MATERIAL_REVIEW.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.MATERIAL_REVIEW.options.REVIEW_ORIGIN"),
            L10NLookup($"{LocalizationRoot}.pages.MATERIAL_REVIEW.options.CONTINUE"),
        };

    internal void Configure(
        string eventInstanceId,
        IZenoAssentBoundaryStateHost stateHost,
        ZenoRouteValidationCatalog catalog)
    {
        AssertMutable();
        ArgumentException.ThrowIfNullOrWhiteSpace(eventInstanceId);
        ArgumentNullException.ThrowIfNull(stateHost);
        ArgumentNullException.ThrowIfNull(catalog);

        _eventInstanceId = eventInstanceId;
        _stateHost = stateHost;
        _catalog = catalog;
        _currentView = null;
    }

    internal bool RestoreFromCurrentState(ZenoRouteRecoveryPlan plan)
    {
        if (_eventInstanceId is null ||
            !string.Equals(_eventInstanceId, plan.EventInstanceId, StringComparison.Ordinal) ||
            plan.Action is not (
                ZenoRouteRecoveryAction.RestoreMaterialReview or
                ZenoRouteRecoveryAction.RestoreCommittedOutcome) ||
            !TryRestoreView(out ZenoAssentPageView view) ||
            plan.Action == ZenoRouteRecoveryAction.RestoreMaterialReview &&
            view.Page != ZenoAssentPage.MaterialReview ||
            plan.Action == ZenoRouteRecoveryAction.RestoreCommittedOutcome &&
            (!plan.Outcome.HasValue || view.Page != ZenoAssentPageFlow.ResultPage(plan.Outcome.Value)))
        {
            return false;
        }

        SetPage(view);
        return true;
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (_stateHost is null && TryRestoreRedesigned() is not null)
            return LockedOptions();
        if (_stateHost?.CurrentState.Route?.Stage == ZenoRouteStage.ZenoClosed) return [];
        if (_stateHost?.CurrentState.PendingOperation?.Kind == ZenoRouteOperationKind.EventClosed) return LockedOptions();
        ZenoAssentPageView view = RestoreViewOrFallback();
        _currentView = view;
        return GenerateOptions(view);
    }

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (_stateHost is null && TryRestoreRedesigned() is { } redesigned)
        {
            if (isPreFinished && !redesigned.Closed)
            {
                SetEventState(RedesignedDescription(redesigned), LockedOptions());
                BlockRedesigned("ZenoAssentBoundary cannot restore redesigned state.");
                return;
            }
            SetEventState(RedesignedDescription(redesigned), LockedOptions());
            return;
        }
        if (_stateHost?.CurrentState.Route?.Stage == ZenoRouteStage.ZenoClosed)
        {
            FinishResolvedRoute();
            return;
        }
        if (_stateHost?.CurrentState.PendingOperation?.Kind == ZenoRouteOperationKind.EventClosed)
        {
            SetEventState(InitialDescription, LockedOptions());
            return;
        }
        if (isPreFinished && _stateHost?.CurrentState.Route?.Stage != ZenoRouteStage.OutcomeCommitted)
            throw new InvalidOperationException("An unresolved Zeno record cannot be pre-finished.");

        SetPage(RestoreViewOrFallback());
    }

    public override async Task AfterEventStarted()
    {
        if (_stateHost is null && TryRestoreRedesigned() is not null)
        {
            await ResumeRedesignedAsync();
            return;
        }
        if (_stateHost?.CurrentState.PendingOperation?.Kind == ZenoRouteOperationKind.EventClosed)
            await _stateHost.CloseAndResumeAsync();
    }

    private async Task ResumeRedesignedAsync()
    {
        if (_redesignedReady || _redesignedBlocked || Interlocked.Exchange(ref _redesignedResolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsRedesignedActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                BlockRedesigned("ZenoAssentTraining run state is unavailable."); return;
            }
            if (TryRestoreRedesigned() is not { } state)
            {
                BlockRedesigned("ZenoAssentTraining saved state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned("ZenoAssentTraining entry persistence is unknown."); return;
            }
            if (state.PendingAction != ZenoAssentTrainingAction.None
                && (!ZenoAssentTrainingFlow.TryCommitPending(state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                BlockRedesigned("The saved ZenoAssentTraining choice remains blocked."); return;
            }
            if (state.GrantsBoltSubKey && !await EnsureBoltSubKeyGrantedAsync())
            {
                BlockRedesigned("ZenoAssentTraining could not verify Bolt Sub-Key grant."); return;
            }
            if (IsRedesignedActiveRoom(run)) ShowRedesignedState(state);
        }
        catch (Exception exception) { BlockRedesigned($"ZenoAssentTraining entry failed: {exception}"); }
        finally { Volatile.Write(ref _redesignedResolving, 0); }
    }

    private async Task ChooseRedesigned(ZenoAssentTrainingState expectedState, string expectedInstanceId,
        ZenoAssentTrainingStage expectedStage, int expectedActionCount, ZenoAssentTrainingAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_redesignedReady || _redesignedBlocked || Interlocked.Exchange(ref _redesignedResolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsRedesignedActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                BlockRedesigned("ZenoAssentTraining run state is unavailable."); return;
            }
            if (shared.ZenoAssentTraining is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != ZenoAssentTrainingAction.None || state.Closed
                || !ZenoAssentTrainingFlow.TryPrepare(state, action)) return;
            _redesignedReady = false;
            SetEventState(RedesignedDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned($"ZenoAssentTraining prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsRedesignedActiveRoom(run) || !ZenoAssentTrainingFlow.TryCommitPending(state))
            {
                BlockRedesigned($"ZenoAssentTraining choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned($"ZenoAssentTraining committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsBoltSubKey && !await EnsureBoltSubKeyGrantedAsync())
            {
                BlockRedesigned("ZenoAssentTraining could not grant Bolt Sub-Key."); return;
            }
            if (IsRedesignedActiveRoom(run)) ShowRedesignedState(state);
        }
        catch (Exception exception) { BlockRedesigned($"ZenoAssentTraining choice failed: {exception}"); }
        finally { Volatile.Write(ref _redesignedResolving, 0); }
    }

    private ZenoAssentTrainingState? TryRestoreRedesigned()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.ZenoAssentTraining is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && state.IsUsable())
            return state;
        return null;
    }

    private bool IsRedesignedActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowRedesignedState(ZenoAssentTrainingState state)
    {
        _redesignedReady = !state.Closed;
        if (state.Closed) SetEventFinished(RedesignedDescription(state));
        else SetEventState(RedesignedDescription(state), GenerateRedesignedOptions(state));
    }

    private IReadOnlyList<EventOption> GenerateRedesignedOptions(ZenoAssentTrainingState state)
    {
        string instanceId = state.InstanceId;
        ZenoAssentTrainingStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return ZenoAssentTrainingFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => ChooseRedesigned(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.REDESIGNED_{ZenoAssentTrainingFlow.StageKey(stage)}.options.{ZenoAssentTrainingFlow.ActionKey(action)}",
                action == ZenoAssentTrainingAction.AcceptBoltSubKey
                    ? HoverTipFactory.FromRelic<ZenoBoltSubKey>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private MegaCrit.Sts2.Core.Localization.LocString RedesignedDescription(ZenoAssentTrainingState state) =>
        L10NLookup($"{LocalizationRoot}.pages.REDESIGNED_{ZenoAssentTrainingFlow.StageKey(state.Stage)}.description");

    private async Task<bool> EnsureBoltSubKeyGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<ZenoBoltSubKey>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<DiogenesEmptyPack>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<ZenoBoltSubKey>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<ZenoBoltSubKey>()) is not null;
    }

    private void BlockRedesigned(string reason)
    {
        _redesignedReady = false;
        _redesignedBlocked = true;
        if (Owner?.RunState is RunState run && IsRedesignedActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    internal void FinishResolvedRoute()
    {
        if (_stateHost?.CurrentState.Route is not { Stage: ZenoRouteStage.ZenoClosed, Outcome: { } outcome })
            throw new InvalidOperationException("Zeno completion has not been committed.");
        if (IsFinished) return;
        SetEventFinished(L10NLookup($"{LocalizationRoot}.pages.{ZenoAssentPageFlow.PageKey(ZenoAssentPageFlow.ResultPage(outcome))}.description"));
    }

    private async Task Choose(ZenoAssentPageOption option)
    {
        if (_currentView is not { } view ||
            _stateHost?.CurrentState.Route is not { } route)
        {
            return;
        }

        ZenoAssentPageAction action = ZenoAssentPageFlow.Choose(route, view, option);
        if (action.Kind == ZenoAssentPageActionKind.Navigate &&
            action.NextPage is { } next &&
            ZenoAssentPageFlow.TryCreateView(route, next, out ZenoAssentPageView nextView))
        {
            SetPage(nextView);
            return;
        }

        if (action.Kind == ZenoAssentPageActionKind.CommitOutcome &&
            action.Outcome is { } outcome &&
            await _stateHost.CommitOutcomeAsync(outcome) &&
            TryRestoreView(out ZenoAssentPageView resultView))
        {
            SetPage(resultView);
            return;
        }

        if (action.Kind == ZenoAssentPageActionKind.RequestClose)
        {
            await _stateHost.CloseAndResumeAsync();
        }
    }

    private void SetPage(ZenoAssentPageView view)
    {
        _currentView = view;
        SetEventState(PageDescription(view), GenerateOptions(view));
    }

    private IReadOnlyList<EventOption> GenerateOptions(ZenoAssentPageView view) =>
        view.Options
            .Select(option => new EventOption(
                this,
                () => Choose(option),
                OptionLocalizationKey(view.Page, option),
                Array.Empty<IHoverTip>()))
            .ToArray();

    private bool TryRestoreView(out ZenoAssentPageView view)
    {
        view = null!;
        return _stateHost is not null &&
            _catalog is not null &&
            ZenoAssentPageFlow.TryRestore(_stateHost.CurrentState, _catalog, out view) &&
            string.Equals(
                _stateHost.CurrentState.Route?.EventInstanceId,
                _eventInstanceId,
                StringComparison.Ordinal);
    }

    private ZenoAssentPageView RestoreViewOrFallback()
    {
        if (!TryRestoreView(out ZenoAssentPageView view))
        {
            throw new InvalidOperationException(
                "ZenoAssentBoundary must be configured with one valid active or committed route instance before it starts.");
        }

        return view;
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(ZenoAssentPageView view)
    {
        string pageKey = ZenoAssentPageFlow.PageKey(view.Page);
        string variant = view.Page == ZenoAssentPage.MaterialReview
            ? view.MaterialVariant switch
            {
                ZenoAssentMaterialVariant.NoMaterialWithStatement => ".NO_MATERIAL_WITH_STATEMENT",
                ZenoAssentMaterialVariant.NoMaterialEmpty => ".NO_MATERIAL_EMPTY",
                _ => string.Empty,
            }
            : string.Empty;
        if (view.Page == ZenoAssentPage.MaterialReview &&
            _stateHost?.CurrentState.Route?.Material is { } material &&
            material.SourceKind == DiogenesStaySwitchEntryPolicy.SourceKind)
        {
            variant = material.ActionFactId switch
            {
                DiogenesStaySwitchEntryPolicy.ContinuedFactId => ".CONTINUED_NO_STATEMENT",
                DiogenesStaySwitchEntryPolicy.RetreatedFactId => ".RETREATED_NO_STATEMENT",
                _ => variant,
            };
        }
        return L10NLookup($"{LocalizationRoot}.pages.{pageKey}{variant}.description");
    }

    private static string OptionLocalizationKey(
        ZenoAssentPage page,
        ZenoAssentPageOption option) =>
        $"{LocalizationRoot}.pages.{ZenoAssentPageFlow.PageKey(page)}.options.{ZenoAssentPageFlow.OptionKey(option)}";
}
