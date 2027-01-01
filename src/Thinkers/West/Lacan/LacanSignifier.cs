using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class LacanSignifier : EventModel
{
    private const string LocalizationRoot = "LACAN_SIGNIFIER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.REQUEST.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.REQUEST.options.BIND_KEEPER"),
            L10NLookup($"{LocalizationRoot}.pages.REQUEST.options.BIND_COURIER"),
            L10NLookup($"{LocalizationRoot}.pages.REQUEST.options.BIND_ARCHIVIST"),
            L10NLookup($"{LocalizationRoot}.pages.INTERRUPTED.options.CLARIFY"),
            L10NLookup($"{LocalizationRoot}.pages.INTERRUPTED.options.CLAIM_NOW"),
            L10NLookup($"{LocalizationRoot}.pages.INTERRUPTED.options.REFUSE_OBJECT"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("LacanSignifier cannot restore its saved event state.");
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
                Block("LacanSignifier run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("LacanSignifier saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("LacanSignifier entry persistence is unknown."); return;
            }
            if (state.PendingAction != LacanSignifierAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved LacanSignifier choice remains blocked for recovery."); return;
            }
            if (state.GrantsRevisedSlip && !await EnsureRevisedSlipGrantedAsync())
            {
                Block("LacanSignifier could not verify Revised Slip replacement on resume."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"LacanSignifier entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(LacanSignifierState expectedState, string expectedInstanceId,
        LacanSignifierStage expectedStage, int expectedActionCount, LacanSignifierAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("LacanSignifier run state is unavailable."); return;
            }
            if (shared.LacanSignifier is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != LacanSignifierAction.None || state.Closed
                || !LacanSignifierFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LacanSignifier prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"LacanSignifier choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LacanSignifier committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"LacanSignifier choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, LacanSignifierState state)
    {
        if (!ReferenceEquals(shared.LacanSignifier, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsSlip = state.IsRedesigned && state.PendingAction is LacanSignifierAction.ConfirmAct2TurnNormRepetition
            or LacanSignifierAction.ConfirmAct3SplitSpeakerSignifier;
        if (!LacanSignifierFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsSlip && !await EnsureRevisedSlipGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureRevisedSlipGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<LacanRevisedSlip>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<FreudDreamFolder>())
            ?? Owner.GetRelicById(ModelDb.GetId<DescartesThinkingLens>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        LacanRevisedSlip slip = (LacanRevisedSlip)ModelDb.Relic<LacanRevisedSlip>().ToMutable();
        await RelicCmd.Obtain(slip, Owner);
        return Owner.GetRelicById(ModelDb.GetId<LacanRevisedSlip>()) is not null;
    }

    private async Task<bool> EnsureDeckRemovalAppliedAsync(RunState run, PhilosophyRunState shared, LacanSignifierState state)
    {
        if (state.RemovalApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
        foreach (CardModel card in selected)
            await CardPileCmd.RemoveFromDeck(card);
        state.RemovalApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.LacanSignifier is { } state)
            actIndex = state.IsRedesigned ? Math.Max(0, state.ActIndex - 1)
                : (state.EdgeId == "WESTERN_EDGE_088" ? 2 : 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(LacanSignifierState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(LacanSignifierState state)
    {
        string instanceId = state.InstanceId;
        LacanSignifierStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return LacanSignifierFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{LacanSignifierFlow.StageKey(stage)}.options.{LacanSignifierFlow.ActionKey(action)}",
                action is LacanSignifierAction.ConfirmAct2TurnNormRepetition or LacanSignifierAction.ConfirmAct3SplitSpeakerSignifier
                    ? HoverTipFactory.FromRelic<LacanRevisedSlip>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private LacanSignifierState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.LacanSignifier is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == LacanSignifierState.CompletionEdgeId
                    && state.ActIndex == 2
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
            && LacanSignifierFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(LacanSignifierState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{LacanSignifierFlow.DescriptionKey(state)}.description");

}
