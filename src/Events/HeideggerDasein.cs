using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class HeideggerDasein : EventModel
{
    private const string LocalizationRoot = "HEIDEGGER_DASEIN";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.BEING_IN_SITUATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DESCRIBE_DASEIN"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_HUSSERL"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HeideggerDasein cannot restore its saved event state.");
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
                Block("HeideggerDasein run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HeideggerDasein saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HeideggerDasein entry persistence is unknown."); return;
            }
            if (state.PendingAction != HeideggerDaseinAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HeideggerDasein choice remains blocked for recovery."); return;
            }
            if (state.GrantsNotchedHammer && !await EnsureNotchedHammerGrantedAsync())
            {
                Block("HeideggerDasein could not verify Notched Hammer replacement on resume."); return;
            }
            if (state.GrantsDeckUpgrade && !await EnsureDeckUpgradeAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HeideggerDasein entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(HeideggerDaseinState expectedState, string expectedInstanceId,
        HeideggerDaseinStage expectedStage, int expectedActionCount, HeideggerDaseinAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HeideggerDasein run state is unavailable."); return;
            }
            if (shared.HeideggerDasein is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HeideggerDaseinAction.None || state.Closed
                || !HeideggerDaseinFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HeideggerDasein prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HeideggerDasein choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HeideggerDasein committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckUpgrade && !await EnsureDeckUpgradeAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HeideggerDasein choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HeideggerDaseinState state)
    {
        if (!ReferenceEquals(shared.HeideggerDasein, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsHammer = state.IsRedesigned && state.PendingAction == HeideggerDaseinAction.ConfirmRecordSituation;
        if (!HeideggerDaseinFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsHammer && !await EnsureNotchedHammerGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureNotchedHammerGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<HeideggerNotchedHammer>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<HusserlEpocheClip>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        HeideggerNotchedHammer hammer = (HeideggerNotchedHammer)ModelDb.Relic<HeideggerNotchedHammer>().ToMutable();
        await RelicCmd.Obtain(hammer, Owner);
        return Owner.GetRelicById(ModelDb.GetId<HeideggerNotchedHammer>()) is not null;
    }

    private async Task<bool> EnsureDeckUpgradeAppliedAsync(RunState run, PhilosophyRunState shared, HeideggerDaseinState state)
    {
        if (state.UpgradeApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
        foreach (CardModel card in selected)
        {
            if (card.IsUpgradable)
                CardCmd.Upgrade(card);
        }
        state.UpgradeApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HeideggerDasein is { } state)
            actIndex = state.IsRedesigned ? Math.Max(0, state.ActIndex - 1)
                : (state.EdgeId == "WESTERN_EDGE_101" ? 2 : 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(HeideggerDaseinState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HeideggerDaseinState state)
    {
        string instanceId = state.InstanceId;
        HeideggerDaseinStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return HeideggerDaseinFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{HeideggerDaseinFlow.StageKey(stage)}.options.{HeideggerDaseinFlow.ActionKey(action)}",
                action == HeideggerDaseinAction.ConfirmRecordSituation
                    ? HoverTipFactory.FromRelic<HeideggerNotchedHammer>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private HeideggerDaseinState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HeideggerDasein is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == HeideggerDaseinState.CompletionEdgeId
                    && state.ActIndex == 1
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
            && HeideggerDaseinFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(HeideggerDaseinState state)
    {
        string key = state.IsRedesigned && state.Stage == HeideggerDaseinStage.RedesignedA
            ? (state.ActIndex == 2 ? "REDESIGNED_A_ACT2" : "REDESIGNED_A_ACT3")
            : HeideggerDaseinFlow.DescriptionKey(state);
        return L10NLookup($"{LocalizationRoot}.pages.{key}.description");
    }

}
