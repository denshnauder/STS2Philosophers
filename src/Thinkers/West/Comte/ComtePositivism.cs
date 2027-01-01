using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class ComtePositivism : EventModel
{
    private const string LocalizationRoot = "COMTE_POSITIVISM";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.THREE_STAGES"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_ANOMALY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_BACON"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("ComtePositivism cannot restore its saved event state.");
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
                Block("ComtePositivism run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("ComtePositivism saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("ComtePositivism entry persistence is unknown."); return;
            }
            if (state.PendingAction != ComtePositivismAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved ComtePositivism choice remains blocked for recovery."); return;
            }
            if (state.GrantsThreeColumnJournal && !await EnsureJournalGrantedAsync())
            {
                Block("ComtePositivism could not verify Three-Column Journal replacement on resume."); return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"ComtePositivism entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(ComtePositivismState expectedState, string expectedInstanceId,
        ComtePositivismStage expectedStage, int expectedActionCount, ComtePositivismAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("ComtePositivism run state is unavailable."); return;
            }
            if (shared.ComtePositivism is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != ComtePositivismAction.None || state.Closed
                || !ComtePositivismFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"ComtePositivism prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"ComtePositivism choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"ComtePositivism committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"ComtePositivism choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, ComtePositivismState state)
    {
        if (!ReferenceEquals(shared.ComtePositivism, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsJournal = state.IsRedesigned && state.PendingAction is
            ComtePositivismAction.ConfirmAct2ThreeColumnJournal
            or ComtePositivismAction.ConfirmAct3ThreeColumnJournal;
        if (!ComtePositivismFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsJournal && !await EnsureJournalGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureJournalGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<ComteThreeColumnJournal>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<BaconCounterexampleBox>())
            ?? Owner.GetRelicById(ModelDb.GetId<DiderotWorkshopLooseleaf>())
            ?? Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        ComteThreeColumnJournal journal = (ComteThreeColumnJournal)ModelDb.Relic<ComteThreeColumnJournal>().ToMutable();
        await RelicCmd.Obtain(journal, Owner);
        return Owner.GetRelicById(ModelDb.GetId<ComteThreeColumnJournal>()) is not null;
    }

    private async Task<bool> EnsureDeckTransformAppliedAsync(RunState run, PhilosophyRunState shared, ComtePositivismState state)
    {
        if (state.TransformApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForTransformation(Owner, prefs);
        foreach (CardModel card in selected)
            await CardCmd.TransformToRandom(card, Owner.RunState.Rng.Niche);
        state.TransformApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 2;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.ComtePositivism is { } state)
        {
            actIndex = state.IsRedesigned
                ? Math.Clamp(state.ActIndex, 2, 3) - 1
                : (state.EdgeId == "WESTERN_EDGE_198" ? 1 : 2);
        }
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(ComtePositivismState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(ComtePositivismState state)
    {
        string instanceId = state.InstanceId;
        ComtePositivismStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return ComtePositivismFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{ComtePositivismFlow.StageKey(stage)}.options.{ComtePositivismFlow.ActionKey(action)}",
                action is ComtePositivismAction.ConfirmAct2ThreeColumnJournal
                    or ComtePositivismAction.ConfirmAct3ThreeColumnJournal
                    ? HoverTipFactory.FromRelic<ComteThreeColumnJournal>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private ComtePositivismState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.ComtePositivism is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == ComtePositivismState.CompletionEdgeId
                    && state.ActIndex == 3
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3")
            && ComtePositivismFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(ComtePositivismState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{ComtePositivismFlow.DescriptionKey(state)}.description");
}
