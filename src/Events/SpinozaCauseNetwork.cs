using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class SpinozaCauseNetwork : EventModel
{
    private const string LocalizationRoot = "SPINOZA_CAUSE_NETWORK";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.LENS_AND_JOURNAL.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
    [
        L10NLookup($"{LocalizationRoot}.pages.LENS_AND_JOURNAL.options.DISSECT_RESENTMENT"),
        L10NLookup($"{LocalizationRoot}.pages.LENS_AND_JOURNAL.options.KEEP_SELF_EXAMINATION"),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("SpinozaCauseNetwork cannot restore its saved event state.");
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
                Block("SpinozaCauseNetwork run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("SpinozaCauseNetwork saved state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("SpinozaCauseNetwork entry persistence is unknown.");
                return;
            }
            if (!HasValidCarrier(run, state))
            {
                Block("SpinozaCauseNetwork requires the line's own practice carrier.");
                return;
            }
            if (state.PendingAction != SpinozaCauseNetworkAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved SpinozaCauseNetwork choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsClearLens && !await EnsureClearLensGrantedAsync())
            {
                Block("SpinozaCauseNetwork could not verify Clear Lens replacement on resume.");
                return;
            }
            if (state.GrantsGrindingFrame && !await EnsureGrindingFrameGrantedAsync())
            {
                Block("SpinozaCauseNetwork could not verify Grinding Frame replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SpinozaCauseNetwork entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(SpinozaCauseNetworkState expectedState, string expectedInstanceId,
        SpinozaCauseNetworkStage expectedStage, int expectedActionCount, SpinozaCauseNetworkAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("SpinozaCauseNetwork run state is unavailable.");
                return;
            }
            if (shared.SpinozaCauseNetwork is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != SpinozaCauseNetworkAction.None || state.Closed
                || !SpinozaCauseNetworkFlow.TryPrepare(state, action)) return;
            if (!HasValidCarrier(run, state))
            {
                Block("SpinozaCauseNetwork requires the line's own practice carrier.");
                return;
            }
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SpinozaCauseNetwork prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"SpinozaCauseNetwork choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SpinozaCauseNetwork committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SpinozaCauseNetwork choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, SpinozaCauseNetworkState state)
    {
        if (!ReferenceEquals(shared.SpinozaCauseNetwork, state)) return false;
        if (state.IsRedesignedMarcus)
        {
            if (!SpinozaCauseNetworkFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsClearLens && !await EnsureClearLensGrantedAsync()) return false;
            return true;
        }
        if (state.IsRedesignedHeraclitus)
        {
            if (!SpinozaCauseNetworkFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsGrindingFrame && !await EnsureGrindingFrameGrantedAsync()) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureGrindingFrameGrantedAsync()
    {
        if (Owner is null) return false;
        HeraclitusLyre? lyre = Owner.Relics.OfType<HeraclitusLyre>().FirstOrDefault();
        if (Owner.Relics.OfType<SpinozaGrindingFrame>().Any())
        {
            if (lyre is not null)
                await RelicCmd.Remove(lyre);
            return true;
        }
        if (lyre is not null)
            await RelicCmd.Remove(lyre);
        await RelicCmd.Obtain<SpinozaGrindingFrame>(Owner);
        return Owner.Relics.OfType<SpinozaGrindingFrame>().Any();
    }

    private async Task<bool> EnsureClearLensGrantedAsync()
    {
        if (Owner is null) return false;
        MarcusCampaignJournal? journal = Owner.Relics.OfType<MarcusCampaignJournal>().FirstOrDefault();
        if (Owner.Relics.OfType<SpinozaClearLens>().Any())
        {
            if (journal is not null)
                await RelicCmd.Remove(journal);
            return true;
        }
        if (journal is not null)
            await RelicCmd.Remove(journal);
        await RelicCmd.Obtain<SpinozaClearLens>(Owner);
        return Owner.Relics.OfType<SpinozaClearLens>().Any();
    }

    private static bool CommitPending(PhilosophyRunState shared, SpinozaCauseNetworkState state) =>
        ReferenceEquals(shared.SpinozaCauseNetwork, state)
        && shared.WesternJourney is { } journey
        && SpinozaCauseNetworkFlow.TryCommitPending(state, journey,
            WesternRouteGraph.LoadEmbedded());

    private bool HasValidCarrier(RunState run, SpinozaCauseNetworkState state)
    {
        if (run.Players.Count != 1 || !ReferenceEquals(run.Players[0], Owner) || Owner is not { } owner)
            return false;
        if (state.IsRedesignedMarcus)
        {
            return state.Closed
                || owner.Relics.OfType<MarcusCampaignJournal>().Any()
                || owner.Relics.OfType<SpinozaClearLens>().Any();
        }
        if (state.IsRedesignedHeraclitus)
        {
            return state.Closed
                || owner.Relics.OfType<HeraclitusLyre>().Any()
                || owner.Relics.OfType<SpinozaGrindingFrame>().Any();
        }
        return owner.Relics.OfType<WesternPracticeRelic>().Any(relic => relic.CanOfferNativeQuestion)
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared is not null
            && shared.CurrentDoctrine is { ThinkerId: var thinkerId }
            && thinkerId == state.SourceThinker;
    }

    private bool IsActiveRoom(RunState run)
    {
        int expectedAct = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SpinozaCauseNetwork is { } state)
        {
            if (state.IsRedesignedMarcus) expectedAct = 2;
            else if (state.IsRedesignedHeraclitusAct1) expectedAct = 0;
            else if (state.IsRedesignedHeraclitusAct2) expectedAct = 1;
        }
        return RouteEventMapBoundary.IsActiveEvent(run, this, expectedAct);
    }

    private void ShowConfirmedState(SpinozaCauseNetworkState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(SpinozaCauseNetworkState state)
    {
        string instanceId = state.InstanceId;
        SpinozaCauseNetworkStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return SpinozaCauseNetworkFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{SpinozaCauseNetworkFlow.StageKey(stage)}.options.{SpinozaCauseNetworkFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(SpinozaCauseNetworkAction action)
    {
        if (action == SpinozaCauseNetworkAction.UnderstandCauses)
            return HoverTipFactory.FromRelicExcludingItself<SpinozaClearLens>().ToArray();
        if (action is SpinozaCauseNetworkAction.AcceptGrindingFrameAct1 or SpinozaCauseNetworkAction.AdoptIntervene)
            return HoverTipFactory.FromRelicExcludingItself<SpinozaGrindingFrame>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private SpinozaCauseNetworkState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SpinozaCauseNetwork is { } state)
        {
            if (state.IsRedesignedMarcus)
            {
                if (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
                    && HasValidCarrier(run, state) && state.IsUsable())
                    return state;
                return null;
            }
            if (state.IsRedesignedHeraclitusAct1)
            {
                if (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1"
                    && HasValidCarrier(run, state) && state.IsUsable())
                    return state;
                return null;
            }
            if (state.IsRedesignedHeraclitusAct2)
            {
                if (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2"
                    && HasValidCarrier(run, state) && state.IsUsable())
                    return state;
                return null;
            }
            if (shared.WesternJourney is { } journey
                && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2"
                && HasValidCarrier(run, state)
                && SpinozaCauseNetworkFlow.IsRouteConsistent(state, journey))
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(SpinozaCauseNetworkState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{SpinozaCauseNetworkFlow.DescriptionKey(state)}.description");
}
