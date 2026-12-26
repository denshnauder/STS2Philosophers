using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class MarxAlienation : EventModel
{
    private const string LocalizationRoot = "MARX_ALIENATION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions
    {
        get
        {
            string page = TryRestoreState()?.IsRousseauSource == true
                ? "INVITATION_ROUSSEAU" : "INVITATION";
            string keep = page == "INVITATION_ROUSSEAU" ? "KEEP_ROUSSEAU" : "KEEP_HEGEL";
            return
            [
                L10NLookup($"{LocalizationRoot}.pages.{page}.options.ALIENATED_LABOR"),
                L10NLookup($"{LocalizationRoot}.pages.{page}.options.HISTORICAL_PROGRESS"),
                L10NLookup($"{LocalizationRoot}.pages.{page}.options.{keep}"),
            ];
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("MarxAlienation cannot restore its saved event state.");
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
                Block("MarxAlienation run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("MarxAlienation saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("MarxAlienation entry persistence is unknown."); return;
            }
            if (state.PendingAction != MarxAlienationAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved MarxAlienation choice remains blocked for recovery."); return;
            }
            if (state.GrantsLaborLedger && !await EnsureLaborLedgerGrantedAsync())
            {
                Block("MarxAlienation could not verify Labor Ledger replacement on resume."); return;
            }
            if (state.GrantsProductionGold && !await EnsureGoldGrantedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"MarxAlienation entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(MarxAlienationState expectedState, string expectedInstanceId,
        MarxAlienationStage expectedStage, int expectedActionCount, MarxAlienationAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("MarxAlienation run state is unavailable."); return;
            }
            if (shared.MarxAlienation is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != MarxAlienationAction.None || state.Closed
                || !MarxAlienationFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MarxAlienation prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"MarxAlienation choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MarxAlienation committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsProductionGold && !await EnsureGoldGrantedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"MarxAlienation choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, MarxAlienationState state)
    {
        if (!ReferenceEquals(shared.MarxAlienation, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsLedger = state.IsRedesigned && state.PendingAction is
            MarxAlienationAction.ConfirmLaborLedger
            or MarxAlienationAction.ConfirmAct1LaborLedger
            or MarxAlienationAction.ConfirmAct2LaborLedger;
        if (!MarxAlienationFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsLedger && !await EnsureLaborLedgerGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureLaborLedgerGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<MarxLaborLedger>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>())
            ?? Owner.GetRelicById(ModelDb.GetId<HegelMutualHammerMark>())
            ?? Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        MarxLaborLedger ledger = (MarxLaborLedger)ModelDb.Relic<MarxLaborLedger>().ToMutable();
        await RelicCmd.Obtain(ledger, Owner);
        return Owner.GetRelicById(ModelDb.GetId<MarxLaborLedger>()) is not null;
    }

    private async Task<bool> EnsureGoldGrantedAsync(RunState run, PhilosophyRunState shared, MarxAlienationState state)
    {
        if (state.GoldRewardApplied || Owner is null) return true;
        await PlayerCmd.GainGold(MarxAlienationState.ProductionConditionsGold, Owner);
        state.GoldRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        if (Owner?.RunState != run
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.MarxAlienation is not { } state) return false;
        return RouteEventMapBoundary.IsActiveEvent(run, this, state.ActIndex - 1);
    }

    private void ShowConfirmedState(MarxAlienationState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(MarxAlienationState state)
    {
        string instanceId = state.InstanceId;
        MarxAlienationStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return MarxAlienationFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{MarxAlienationFlow.PageKey(state)}.options.{MarxAlienationFlow.ActionKey(state, action)}",
                action is MarxAlienationAction.ConfirmLaborLedger
                    or MarxAlienationAction.ConfirmAct1LaborLedger
                    or MarxAlienationAction.ConfirmAct2LaborLedger
                    ? HoverTipFactory.FromRelic<MarxLaborLedger>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private MarxAlienationState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MarxAlienation is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && MarxAlienationFlow.IsRouteConsistent(state, journey)) return state;
        return null;
    }

    private void Block(string reason)
    {
        _ready = false; _blocked = true;
        if (Owner?.RunState is RunState run && IsActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(MarxAlienationState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{MarxAlienationFlow.DescriptionKey(state)}.description");
}
