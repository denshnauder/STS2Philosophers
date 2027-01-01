using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class DeweyPublicExperiment : EventModel
{
    private const string LocalizationRoot = "DEWEY_PUBLIC_EXPERIMENT";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.PUBLIC_EXPERIMENT"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_INQUIRY_COMMUNITY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_PEIRCE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("DeweyPublicExperiment cannot restore its saved event state.");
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
                Block("DeweyPublicExperiment run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("DeweyPublicExperiment saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("DeweyPublicExperiment entry persistence is unknown."); return;
            }
            if (state.PendingAction != DeweyPublicExperimentAction.None
                && (!CommitPending(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved DeweyPublicExperiment choice remains blocked for recovery."); return;
            }
            if (state.GrantsTrialCharter && !await EnsureTrialCharterGrantedAsync())
            {
                Block("DeweyPublicExperiment could not verify Trial Charter grant on resume."); return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("DeweyPublicExperiment could not apply upgrade reward on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DeweyPublicExperiment entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(DeweyPublicExperimentState expectedState, string expectedInstanceId,
        DeweyPublicExperimentStage expectedStage, int expectedActionCount, DeweyPublicExperimentAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("DeweyPublicExperiment run state is unavailable."); return;
            }
            if (shared.DeweyPublicExperiment is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != DeweyPublicExperimentAction.None || state.Closed
                || !DeweyPublicExperimentFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DeweyPublicExperiment prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"DeweyPublicExperiment choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DeweyPublicExperiment committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsTrialCharter && !await EnsureTrialCharterGrantedAsync())
            {
                Block("DeweyPublicExperiment could not grant Trial Charter."); return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("DeweyPublicExperiment could not apply upgrade reward."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DeweyPublicExperiment choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private static bool CommitPending(PhilosophyRunState shared, DeweyPublicExperimentState state) =>
        ReferenceEquals(shared.DeweyPublicExperiment, state) && shared.WesternJourney is { } journey
        && DeweyPublicExperimentFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(DeweyPublicExperimentState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(DeweyPublicExperimentState state)
    {
        string instanceId = state.InstanceId;
        DeweyPublicExperimentStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return DeweyPublicExperimentFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{DeweyPublicExperimentFlow.StageKey(stage)}.options.{DeweyPublicExperimentFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(DeweyPublicExperimentAction action)
    {
        if (action == DeweyPublicExperimentAction.AcceptTrialCharter)
        {
            try { return HoverTipFactory.FromRelic<DeweyTrialCharter>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureTrialCharterGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<DeweyTrialCharter>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<PeirceTestVial>())
            ?? Owner.GetRelicById(ModelDb.GetId<JamesBridgePass>())
            ?? Owner.GetRelicById(ModelDb.GetId<SocratesQuestionCup>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<DeweyTrialCharter>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<DeweyTrialCharter>()) is not null;
    }

    private async Task<bool> ApplyUpgradeRewardAsync(RunState run, PhilosophyRunState shared,
        DeweyPublicExperimentState state)
    {
        if (Owner is null) return false;
        if (state.UpgradeRewardApplied) return true;
        if (Owner.Deck.Cards.Any(c => c.IsUpgradable))
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
            IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (CardModel card in selected) CardCmd.Upgrade(card);
        }
        state.UpgradeRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private DeweyPublicExperimentState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.DeweyPublicExperiment is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && DeweyPublicExperimentFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(DeweyPublicExperimentState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{DeweyPublicExperimentFlow.DescriptionKey(state)}.description");
}
