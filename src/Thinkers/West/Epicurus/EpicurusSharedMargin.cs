using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class EpicurusSharedMargin : EventModel
{
    private const string LocalizationRoot = "EPICURUS_SHARED_MARGIN";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(EpicurusMarginStage.Invitation);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ACCEPT_INVITATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE_INVITATION"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("EpicurusSharedMargin cannot restore its saved event state.");
            return;
        }
        SetEventState(PageDescription(state.Stage), LockedOptions());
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
                Block("EpicurusSharedMargin run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("EpicurusSharedMargin saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("EpicurusSharedMargin entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != EpicurusMarginAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved EpicurusSharedMargin choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsBreadKnife && !await EnsureBreadKnifeGrantedAsync())
            {
                Block("EpicurusSharedMargin could not verify Bread Knife grant on resume.");
                return;
            }
            if (state.NeedsCardRemoval && !await EnsureCardRemovalAppliedAsync(run, shared, state))
            {
                Block("EpicurusSharedMargin could not complete card removal on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"EpicurusSharedMargin entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(EpicurusSharedMarginState expectedState, string expectedInstanceId,
        EpicurusMarginStage expectedStage, int expectedActionCount, EpicurusMarginAction action)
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
                Block("EpicurusSharedMargin run state is unavailable.");
                return;
            }
            if (shared.EpicurusSharedMargin is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != EpicurusMarginAction.None || state.Closed
                || !EpicurusSharedMarginFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"EpicurusSharedMargin prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"EpicurusSharedMargin choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"EpicurusSharedMargin committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"EpicurusSharedMargin choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, EpicurusSharedMarginState state)
    {
        if (!ReferenceEquals(shared.EpicurusSharedMargin, state)) return false;
        if (!EpicurusSharedMarginFlow.TryCommitPending(state)) return false;
        if (state.GrantsBreadKnife && !await EnsureBreadKnifeGrantedAsync()) return false;
        if (state.NeedsCardRemoval && !await EnsureCardRemovalAppliedAsync(run, shared, state)) return false;
        if (state.NeedsHealReward && !await EnsureHealRewardAppliedAsync(run, shared, state)) return false;
        return true;
    }

    private async Task<bool> EnsureBreadKnifeGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<EpicurusBreadKnife>().Any())
        {
            foreach (RelicModel old in Owner.Relics.Where(r => r is DemocritusVoidBoard or EmpedoclesFourRootsBox or ProtagorasDualCounter).ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.Where(r => r is DemocritusVoidBoard or EmpedoclesFourRootsBox or ProtagorasDualCounter).ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<EpicurusBreadKnife>(Owner);
        return Owner.Relics.OfType<EpicurusBreadKnife>().Any();
    }

    private async Task<bool> EnsureHealRewardAppliedAsync(RunState run, PhilosophyRunState shared, EpicurusSharedMarginState state)
    {
        if (state.HealRewardApplied || Owner is null) return true;
        await CreatureCmd.Heal(Owner.Creature, EpicurusSharedMarginState.FlexibleMarginHealAmount);
        state.HealRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private async Task<bool> EnsureCardRemovalAppliedAsync(RunState run, PhilosophyRunState shared, EpicurusSharedMarginState state)
    {
        if (state.CardRemovalApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
        foreach (CardModel card in selected)
            await CardPileCmd.RemoveFromDeck(card);
        state.CardRemovalApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, EpicurusSharedMarginState state) =>
        ReferenceEquals(shared.EpicurusSharedMargin, state) && EpicurusSharedMarginFlow.TryCommitPending(state);

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(EpicurusSharedMarginState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(EpicurusSharedMarginState state)
    {
        string instanceId = state.InstanceId;
        EpicurusMarginStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return EpicurusSharedMarginFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{EpicurusSharedMarginFlow.StageKey(stage)}.options.{EpicurusSharedMarginFlow.ActionKey(action)}",
                action is EpicurusMarginAction.RecordDesireBoundary or EpicurusMarginAction.AcceptMutualBreadKnife
                    ? HoverTipFactory.FromRelicExcludingItself<EpicurusBreadKnife>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private EpicurusSharedMarginState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.EpicurusSharedMargin is { } state && state.IsUsable()) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(EpicurusMarginStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{EpicurusSharedMarginFlow.StageKey(stage)}.description");
}
