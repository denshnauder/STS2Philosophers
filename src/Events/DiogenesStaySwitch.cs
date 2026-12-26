using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class DiogenesStaySwitch : EventModel, IZenoRouteEventSceneIdentity
{
    private const string LocalizationRoot = "DIOGENES_STAY_SWITCH";

    private IDiogenesStaySwitchStateHost? _stateHost;
    private ZenoRouteValidationCatalog? _catalog;
    private DiogenesStaySwitchPageView? _currentView;
    private DiogenesStaySwitchEntryRecord? _entry;
    private int _redesignedResolving;
    private bool _redesignedReady;
    private bool _redesignedBlocked;

    ZenoRouteObservedEventKind IZenoRouteEventSceneIdentity.RouteEventKind => ZenoRouteObservedEventKind.Diogenes;
    string? IZenoRouteEventSceneIdentity.RouteEventInstanceId => _entry?.RunId;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(DiogenesStaySwitchPage.RouteChoice);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.ROUTE_CHOICE.options.REVIEW_STATEMENT"),
            L10NLookup($"{LocalizationRoot}.pages.ROUTE_CHOICE.options.REVIEW_PRACTICE"),
            L10NLookup($"{LocalizationRoot}.pages.ROUTE_CHOICE.options.STAY"),
            L10NLookup($"{LocalizationRoot}.pages.ROUTE_CHOICE.options.LEARN_ABOUT_ZENO"),
        };

    internal void Configure(
        IDiogenesStaySwitchStateHost stateHost,
        ZenoRouteValidationCatalog catalog,
        DiogenesStaySwitchEntryRecord? entry = null)
    {
        AssertMutable();
        ArgumentNullException.ThrowIfNull(stateHost);
        ArgumentNullException.ThrowIfNull(catalog);

        _stateHost = stateHost;
        _catalog = catalog;
        _entry = entry;
        _currentView = null;
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (_stateHost is null && TryRestoreRedesigned() is not null)
            return RedesignedLockedOptions();
        if (_entry?.Closed == true) return [];
        DiogenesStaySwitchPageView view = RestoreViewOrThrow();
        _currentView = view;
        return GenerateOptions(view);
    }

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (_stateHost is null && TryRestoreRedesigned() is { } redesigned)
        {
            if (isPreFinished && !redesigned.Closed)
            {
                SetEventState(RedesignedDescription(redesigned), RedesignedLockedOptions());
                BlockRedesigned("DiogenesStaySwitch cannot restore redesigned state.");
                return;
            }
            SetEventState(RedesignedDescription(redesigned), RedesignedLockedOptions());
            return;
        }
        if (_entry?.Closed == true)
        {
            FinishResolvedEntry();
            return;
        }
        if (isPreFinished) throw new InvalidOperationException("An unresolved Diogenes record cannot be pre-finished.");

        SetPage(RestoreViewOrThrow());
    }

    public override Task AfterEventStarted() =>
        _stateHost is null && TryRestoreRedesigned() is not null
            ? ResumeRedesignedAsync()
            : base.AfterEventStarted();

    private async Task ResumeRedesignedAsync()
    {
        if (_redesignedReady || _redesignedBlocked || Interlocked.Exchange(ref _redesignedResolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsRedesignedActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                BlockRedesigned("DiogenesSelfSufficiency run state is unavailable."); return;
            }
            if (TryRestoreRedesigned() is not { } state)
            {
                BlockRedesigned("DiogenesSelfSufficiency saved state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned("DiogenesSelfSufficiency entry persistence is unknown."); return;
            }
            if (state.PendingAction != DiogenesSelfSufficiencyAction.None
                && (!DiogenesSelfSufficiencyFlow.TryCommitPending(state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                BlockRedesigned("The saved DiogenesSelfSufficiency choice remains blocked."); return;
            }
            if (state.GrantsEmptyPack && !await EnsureEmptyPackGrantedAsync())
            {
                BlockRedesigned("DiogenesSelfSufficiency could not verify Empty Pack grant."); return;
            }
            if (state.NeedsSelfSufficientReward && !state.SelfSufficientRewardApplied
                && !await ApplySelfSufficientRewardAsync(run, shared, state))
            {
                BlockRedesigned("DiogenesSelfSufficiency could not apply self-sufficient reward."); return;
            }
            if (IsRedesignedActiveRoom(run)) ShowRedesignedState(state);
        }
        catch (Exception exception) { BlockRedesigned($"DiogenesSelfSufficiency entry failed: {exception}"); }
        finally { Volatile.Write(ref _redesignedResolving, 0); }
    }

    private async Task ChooseRedesigned(DiogenesSelfSufficiencyState expectedState, string expectedInstanceId,
        DiogenesSelfSufficiencyStage expectedStage, int expectedActionCount, DiogenesSelfSufficiencyAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_redesignedReady || _redesignedBlocked || Interlocked.Exchange(ref _redesignedResolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsRedesignedActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                BlockRedesigned("DiogenesSelfSufficiency run state is unavailable."); return;
            }
            if (shared.DiogenesSelfSufficiency is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != DiogenesSelfSufficiencyAction.None || state.Closed
                || !DiogenesSelfSufficiencyFlow.TryPrepare(state, action)) return;
            _redesignedReady = false;
            SetEventState(RedesignedDescription(state), RedesignedLockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned($"DiogenesSelfSufficiency prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsRedesignedActiveRoom(run) || !DiogenesSelfSufficiencyFlow.TryCommitPending(state))
            {
                BlockRedesigned($"DiogenesSelfSufficiency choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                BlockRedesigned($"DiogenesSelfSufficiency committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsEmptyPack && !await EnsureEmptyPackGrantedAsync())
            {
                BlockRedesigned("DiogenesSelfSufficiency could not grant Empty Pack."); return;
            }
            if (state.NeedsSelfSufficientReward && !state.SelfSufficientRewardApplied
                && !await ApplySelfSufficientRewardAsync(run, shared, state))
            {
                BlockRedesigned("DiogenesSelfSufficiency could not apply self-sufficient reward."); return;
            }
            if (IsRedesignedActiveRoom(run)) ShowRedesignedState(state);
        }
        catch (Exception exception) { BlockRedesigned($"DiogenesSelfSufficiency choice failed: {exception}"); }
        finally { Volatile.Write(ref _redesignedResolving, 0); }
    }

    private DiogenesSelfSufficiencyState? TryRestoreRedesigned()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.DiogenesSelfSufficiency is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2"
            && state.IsUsable())
            return state;
        return null;
    }

    private bool IsRedesignedActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowRedesignedState(DiogenesSelfSufficiencyState state)
    {
        _redesignedReady = !state.Closed;
        if (state.Closed) SetEventFinished(RedesignedDescription(state));
        else SetEventState(RedesignedDescription(state), GenerateRedesignedOptions(state));
    }

    private IReadOnlyList<EventOption> RedesignedLockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateRedesignedOptions(DiogenesSelfSufficiencyState state)
    {
        string instanceId = state.InstanceId;
        DiogenesSelfSufficiencyStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return DiogenesSelfSufficiencyFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => ChooseRedesigned(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.REDESIGNED_{DiogenesSelfSufficiencyFlow.StageKey(stage)}.options.{DiogenesSelfSufficiencyFlow.ActionKey(action)}",
                action == DiogenesSelfSufficiencyAction.AcceptEmptyPack
                    ? HoverTipFactory.FromRelic<DiogenesEmptyPack>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private MegaCrit.Sts2.Core.Localization.LocString RedesignedDescription(DiogenesSelfSufficiencyState state) =>
        L10NLookup($"{LocalizationRoot}.pages.REDESIGNED_{DiogenesSelfSufficiencyFlow.StageKey(state.Stage)}.description");

    private async Task<bool> EnsureEmptyPackGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<DiogenesEmptyPack>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<ProtagorasDualCounter>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<DiogenesEmptyPack>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<DiogenesEmptyPack>()) is not null;
    }

    private async Task<bool> ApplySelfSufficientRewardAsync(RunState run, PhilosophyRunState shared,
        DiogenesSelfSufficiencyState state)
    {
        if (state.SelfSufficientRewardApplied || Owner is null) return true;
        if (Owner.Deck.Cards.Any(c => c.IsRemovable))
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1);
            IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
            foreach (CardModel card in selected) await CardPileCmd.RemoveFromDeck(card);
        }
        await CreatureCmd.Heal(Owner.Creature, DiogenesSelfSufficiencyState.SelfSufficientHealAmount);
        state.SelfSufficientRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private void BlockRedesigned(string reason)
    {
        _redesignedReady = false;
        _redesignedBlocked = true;
        if (Owner?.RunState is RunState run && IsRedesignedActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, RedesignedLockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    internal void FinishResolvedEntry()
    {
        if (IsFinished) return;
        DiogenesStaySwitchPage page = _stateHost?.CurrentState.Route?.Stage == ZenoRouteStage.DiogenesClosed
            ? DiogenesStaySwitchPage.ResultStay : DiogenesStaySwitchPage.ResultSwitch;
        SetEventFinished(PageDescription(page));
    }

    private async Task Choose(DiogenesStaySwitchPageOption option)
    {
        if (_currentView is not { } view ||
            _stateHost?.CurrentState.Route is not { } route)
        {
            return;
        }

        DiogenesStaySwitchPageAction action =
            DiogenesStaySwitchPageFlow.Choose(route, view, option);
        if (action.Kind == DiogenesStaySwitchPageActionKind.Navigate &&
            action.NextPage is { } next &&
            DiogenesStaySwitchPageFlow.TryCreateView(
                route,
                next,
                out DiogenesStaySwitchPageView nextView))
        {
            SetPage(nextView);
            return;
        }

        bool committed = action.Kind switch
        {
            DiogenesStaySwitchPageActionKind.CommitStay =>
                await _stateHost.CommitStayAsync(),
            DiogenesStaySwitchPageActionKind.CommitSwitch =>
                await _stateHost.CommitSwitchAsync(),
            _ => false,
        };
        if (committed && TryRestoreView(out DiogenesStaySwitchPageView resultView))
        {
            SetPage(resultView);
            return;
        }

        if (action.Kind == DiogenesStaySwitchPageActionKind.RequestClose)
        {
            await _stateHost.CloseAndResumeAsync();
        }
    }

    private void SetPage(DiogenesStaySwitchPageView view)
    {
        _currentView = view;
        SetEventState(PageDescription(view.Page), GenerateOptions(view));
    }

    private IReadOnlyList<EventOption> GenerateOptions(DiogenesStaySwitchPageView view) =>
        view.Options
            .Select(option => new EventOption(
                this,
                () => Choose(option),
                OptionLocalizationKey(view.Page, option),
                Array.Empty<IHoverTip>()))
            .ToArray();

    private bool TryRestoreView(out DiogenesStaySwitchPageView view)
    {
        view = null!;
        return _stateHost is not null &&
            _catalog is not null &&
            DiogenesStaySwitchPageFlow.TryRestore(_stateHost.CurrentState, _catalog, out view);
    }

    private DiogenesStaySwitchPageView RestoreViewOrThrow()
    {
        if (!TryRestoreView(out DiogenesStaySwitchPageView view))
        {
            throw new InvalidOperationException(
                "DiogenesStaySwitch requires one unresolved or committed route without a pending transaction.");
        }

        return view;
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(DiogenesStaySwitchPage page)
    {
        string suffix = page == DiogenesStaySwitchPage.PracticeReview
            ? _entry?.Practice switch
            {
                { Foregone: >= 2 } => ".REPEATED",
                { Foregone: 1 } => ".ONCE",
                { Used: > 0 } => ".USED_SUPPORT",
                _ => ".NO_OBSERVATION",
            }
            : _entry is not null && page is
            DiogenesStaySwitchPage.RouteChoice or DiogenesStaySwitchPage.StatementReview or
            DiogenesStaySwitchPage.ResultStay or DiogenesStaySwitchPage.ResultSwitch
            ? _entry.Facts?.Action switch
            {
                SocratesVirtueAction.Continued => ".CONTINUED",
                SocratesVirtueAction.Retreated => ".RETREATED",
                _ => ".NO_MATERIAL",
            }
            : string.Empty;
        var description = L10NLookup($"{LocalizationRoot}.pages.{DiogenesStaySwitchPageFlow.PageKey(page)}.description{suffix}");
        if (_entry?.Facts is { } facts)
        {
            description.AddObj("HitPointLoss", facts.RetainedHitPointLoss);
            description.AddObj("PotionCount", facts.ConsumedPotionCount);
        }
        if (_entry?.Practice is { } practice)
        {
            description.AddObj("EligibleCount", practice.Eligible);
            description.AddObj("ForegoneCount", practice.Foregone);
            description.AddObj("UsedCount", practice.Used);
        }
        return description;
    }

    private static string OptionLocalizationKey(
        DiogenesStaySwitchPage page,
        DiogenesStaySwitchPageOption option) =>
        $"{LocalizationRoot}.pages.{DiogenesStaySwitchPageFlow.PageKey(page)}.options.{DiogenesStaySwitchPageFlow.OptionKey(option)}";
}
