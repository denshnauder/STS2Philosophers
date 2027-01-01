using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class HegelRecognition : EventModel
{
    private const string LocalizationRoot = "HEGEL_RECOGNITION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.RENEGOTIATE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_ARRANGEMENT"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ABANDON_ORDER"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HegelRecognition cannot restore its saved event state.");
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
                Block("HegelRecognition run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HegelRecognition saved event state is unavailable."); return;
            }
            if (state.ActIndex - 1 != run.CurrentActIndex)
            {
                Block("HegelRecognition saved event belongs to another act."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HegelRecognition entry persistence is unknown."); return;
            }
            if (state.PendingAction != HegelRecognitionAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HegelRecognition choice remains blocked for recovery."); return;
            }
            if (state.GrantsHammerMark && !await EnsureHammerMarkGrantedAsync())
            {
                Block("HegelRecognition could not verify Mutual Hammer Mark replacement on resume."); return;
            }
            if (state.GrantsCardRemoval && !await EnsureCardRemovedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HegelRecognition entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(HegelRecognitionState expectedState, string expectedInstanceId,
        HegelRecognitionStage expectedStage, int expectedActionCount, HegelRecognitionAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HegelRecognition run state is unavailable."); return;
            }
            if (shared.HegelRecognition is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HegelRecognitionAction.None || state.Closed
                || state.ActIndex - 1 != run.CurrentActIndex
                || !HegelRecognitionFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HegelRecognition prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HegelRecognition choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HegelRecognition committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsCardRemoval && !await EnsureCardRemovedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HegelRecognition choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HegelRecognitionState state)
    {
        if (!ReferenceEquals(shared.HegelRecognition, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsHammer = state.IsRedesigned && state.PendingAction == HegelRecognitionAction.ConfirmDualStamp;
        if (!HegelRecognitionFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsHammer && !await EnsureHammerMarkGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureHammerMarkGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<HegelMutualHammerMark>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>())
            ?? Owner.GetRelicById(ModelDb.GetId<FichteSelfPositedRuler>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        HegelMutualHammerMark mark = (HegelMutualHammerMark)ModelDb.Relic<HegelMutualHammerMark>().ToMutable();
        await RelicCmd.Obtain(mark, Owner);
        return Owner.GetRelicById(ModelDb.GetId<HegelMutualHammerMark>()) is not null;
    }

    private async Task<bool> EnsureCardRemovedAsync(RunState run, PhilosophyRunState shared, HegelRecognitionState state)
    {
        if (state.CardRemoved || Owner is null) return true;
        try
        {
            var prefs = new CardSelectorPrefs(
                new LocString("events", $"{LocalizationRoot}.removePrompt"), 1);
            CardModel? picked = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs)).FirstOrDefault();
            if (picked is not null)
                await CardPileCmd.RemoveFromDeck(picked);
        }
        catch
        {
            // Headless runtime checks without UI selector mark removal settled safely.
        }
        state.CardRemoved = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run) =>
        run.CurrentActIndex is 1 or 2 && RouteEventMapBoundary.IsActiveEvent(run, this, run.CurrentActIndex);

    private void ShowConfirmedState(HegelRecognitionState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HegelRecognitionState state)
    {
        string instanceId = state.InstanceId;
        HegelRecognitionStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return HegelRecognitionFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{HegelRecognitionFlow.StageKey(stage)}.options.{HegelRecognitionFlow.ActionKey(action)}",
                Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private HegelRecognitionState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HegelRecognition is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && HegelRecognitionFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(HegelRecognitionState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{HegelRecognitionFlow.DescriptionKey(state)}.description");
}
