using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class HorkheimerReason : EventModel
{
    private const string LocalizationRoot = "HORKHEIMER_REASON";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.INSTRUMENTAL_REASON"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.CULTURE_INDUSTRY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_MARX"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HorkheimerReason cannot restore its saved event state.");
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
                Block("HorkheimerReason run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HorkheimerReason saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HorkheimerReason entry persistence is unknown."); return;
            }
            if (state.PendingAction != HorkheimerReasonAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HorkheimerReason choice remains blocked for recovery."); return;
            }
            if (state.GrantsPunchCard && !await EnsurePunchCardGrantedAsync())
            {
                Block("HorkheimerReason could not verify Punch Card replacement on resume."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HorkheimerReason entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(HorkheimerReasonState expectedState, string expectedInstanceId,
        HorkheimerReasonStage expectedStage, int expectedActionCount, HorkheimerReasonAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HorkheimerReason run state is unavailable."); return;
            }
            if (shared.HorkheimerReason is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HorkheimerReasonAction.None || state.Closed
                || !HorkheimerReasonFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HorkheimerReason prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HorkheimerReason choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HorkheimerReason committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HorkheimerReason choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HorkheimerReasonState state)
    {
        if (!ReferenceEquals(shared.HorkheimerReason, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsPunchCard = state.IsRedesigned && state.PendingAction is
            HorkheimerReasonAction.ConfirmAct2PunchCard
            or HorkheimerReasonAction.ConfirmAct3PunchCard;
        if (!HorkheimerReasonFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsPunchCard && !await EnsurePunchCardGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsurePunchCardGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<HorkheimerPunchCard>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<MarxLaborLedger>())
            ?? Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        HorkheimerPunchCard card = (HorkheimerPunchCard)ModelDb.Relic<HorkheimerPunchCard>().ToMutable();
        await RelicCmd.Obtain(card, Owner);
        return Owner.GetRelicById(ModelDb.GetId<HorkheimerPunchCard>()) is not null;
    }

    private async Task<bool> EnsureDeckRemovalAppliedAsync(RunState run, PhilosophyRunState shared, HorkheimerReasonState state)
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
            && shared?.HorkheimerReason is { } state)
        {
            actIndex = state.IsRedesigned
                ? Math.Clamp(state.ActIndex, 2, 3) - 1
                : (state.EdgeId == "WESTERN_EDGE_119" ? 2 : 1);
        }
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(HorkheimerReasonState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HorkheimerReasonState state)
    {
        string instanceId = state.InstanceId;
        HorkheimerReasonStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return HorkheimerReasonFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{HorkheimerReasonFlow.StageKey(stage)}.options.{HorkheimerReasonFlow.ActionKey(action)}",
                action is HorkheimerReasonAction.ConfirmAct2PunchCard
                    or HorkheimerReasonAction.ConfirmAct3PunchCard
                    ? HoverTipFactory.FromRelic<HorkheimerPunchCard>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private HorkheimerReasonState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HorkheimerReason is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == HorkheimerReasonState.CompletionEdgeId
                    && state.ActIndex == 1
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
            && HorkheimerReasonFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(HorkheimerReasonState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{HorkheimerReasonFlow.DescriptionKey(state)}.description");
}
