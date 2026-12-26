using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class NewtonTwoSites : EventModel
{
    private const string LocalizationRoot = "NEWTON_TWO_SITES";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
    [
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ACCEPT"),
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE"),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("NewtonTwoSites cannot restore its saved event state.");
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
                Block("NewtonTwoSites run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("NewtonTwoSites saved state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("NewtonTwoSites entry persistence is unknown.");
                return;
            }
            if (!state.IsRedesigned && !HasValidCarrier(run))
            {
                Block("NewtonTwoSites requires an owned SocratesQuestionCup carrier.");
                return;
            }
            if (state.PendingAction != NewtonTwoSitesAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved NewtonTwoSites choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsTideRuler && !await EnsureTideRulerGrantedAsync())
            {
                Block("NewtonTwoSites could not verify Tide Ruler grant on resume.");
                return;
            }
            if (state.NeedsGoldReward && !await EnsureGoldRewardAppliedAsync(run, shared, state))
            {
                Block("NewtonTwoSites could not apply gold reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"NewtonTwoSites entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(NewtonTwoSitesState expectedState, string expectedInstanceId,
        NewtonTwoSitesStage expectedStage, int expectedActionCount, NewtonTwoSitesAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("NewtonTwoSites run state is unavailable.");
                return;
            }
            if (!expectedState.IsRedesigned && !HasValidCarrier(run))
            {
                Block("NewtonTwoSites requires an owned SocratesQuestionCup carrier.");
                return;
            }
            if (shared.NewtonTwoSites is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != NewtonTwoSitesAction.None || state.Closed
                || !NewtonTwoSitesFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"NewtonTwoSites prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"NewtonTwoSites choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"NewtonTwoSites committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"NewtonTwoSites choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, NewtonTwoSitesState state)
    {
        if (!ReferenceEquals(shared.NewtonTwoSites, state)) return false;
        if (state.IsRedesigned)
        {
            if (!state.IsUsable() || state.Closed || state.PendingAction == NewtonTwoSitesAction.None) return false;
            NewtonTwoSitesFlow.Apply(state, state.PendingAction);
            if (!state.IsUsable()) return false;
            if (state.GrantsTideRuler && !await EnsureTideRulerGrantedAsync()) return false;
            if (state.NeedsGoldReward && !await EnsureGoldRewardAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureTideRulerGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<NewtonTideRuler>().Any())
        {
            foreach (RelicModel old in Owner.Relics.Where(r => r is BaconCounterexampleBox or SocratesQuestionCup
                or CopernicusHeliocentricAstrolabe or GalileoInclinedRuler).ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.Where(r => r is BaconCounterexampleBox or SocratesQuestionCup
            or CopernicusHeliocentricAstrolabe or GalileoInclinedRuler).ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<NewtonTideRuler>(Owner);
        return Owner.Relics.OfType<NewtonTideRuler>().Any();
    }

    private async Task<bool> EnsureGoldRewardAppliedAsync(RunState run, PhilosophyRunState shared, NewtonTwoSitesState state)
    {
        if (state.GoldRewardApplied || Owner is null) return true;
        await PlayerCmd.GainGold(85m, Owner);
        state.GoldRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, NewtonTwoSitesState state) =>
        ReferenceEquals(shared.NewtonTwoSites, state)
        && shared.WesternJourney is { } journey
        && NewtonTwoSitesFlow.TryCommitPending(state, journey,
            shared.SextusOpposedAppearances, shared.DescartesMethodicReconstruction,
            WesternRouteGraph.LoadEmbedded());

    private bool HasValidCarrier(RunState run) =>
        run.Players.Count == 1
        && ReferenceEquals(run.Players[0], Owner)
        && Owner is { } owner
        && owner.Relics.OfType<SocratesQuestionCup>().FirstOrDefault() is { } cup
        && cup.CanOfferNativeQuestion;

    private bool IsActiveRoom(RunState run) =>
        RouteEventMapBoundary.IsActiveEvent(run, this, 2)
        || RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(NewtonTwoSitesState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(NewtonTwoSitesState state)
    {
        string instanceId = state.InstanceId;
        NewtonTwoSitesStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return NewtonTwoSitesFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{NewtonTwoSitesFlow.StageKey(stage)}.options.{NewtonTwoSitesFlow.ActionKey(action)}",
                action is NewtonTwoSitesAction.TakeTideRulerAct2 or NewtonTwoSitesAction.TakeTideRulerAct3
                    ? HoverTipFactory.FromRelicExcludingItself<NewtonTideRuler>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private NewtonTwoSitesState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.NewtonTwoSites is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}")
        {
            if (state.IsRedesigned)
                return state.IsUsable() ? state : null;
            if (shared.WesternJourney is { } journey
                && HasValidCarrier(run)
                && NewtonTwoSitesFlow.IsRouteConsistent(state, journey,
                    shared.SextusOpposedAppearances, shared.DescartesMethodicReconstruction))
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(NewtonTwoSitesState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{NewtonTwoSitesFlow.DescriptionKey(state)}.description");
}
