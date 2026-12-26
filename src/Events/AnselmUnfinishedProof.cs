using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class AnselmUnfinishedProof : EventModel
{
    private const string LocalizationRoot = "ANSELM_UNFINISHED_PROOF";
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
            Block("AnselmUnfinishedProof cannot restore its saved event state.");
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
                Block("AnselmUnfinishedProof run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AnselmUnfinishedProof saved state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AnselmUnfinishedProof entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AnselmProofAction.None
                && (!CommitPending(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AnselmUnfinishedProof choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsBlankProofPage && !await EnsureBlankProofPageGrantedAsync())
            {
                Block("AnselmUnfinishedProof could not verify Blank Proof Page grant on resume.");
                return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("AnselmUnfinishedProof could not apply upgrade reward on resume.");
                return;
            }
            if (state.NeedsRemoveReward && !state.RemoveRewardApplied
                && !await ApplyRemoveRewardAsync(run, shared, state))
            {
                Block("AnselmUnfinishedProof could not apply remove reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"AnselmUnfinishedProof entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(AnselmUnfinishedProofState expectedState, string expectedInstanceId,
        AnselmProofStage expectedStage, int expectedActionCount, AnselmProofAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("AnselmUnfinishedProof run state is unavailable.");
                return;
            }
            if (shared.AnselmUnfinishedProof is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AnselmProofAction.None || state.Closed
                || !AnselmUnfinishedProofFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnselmUnfinishedProof prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"AnselmUnfinishedProof choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnselmUnfinishedProof committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsBlankProofPage && !await EnsureBlankProofPageGrantedAsync())
            {
                Block("AnselmUnfinishedProof could not grant Blank Proof Page.");
                return;
            }
            if (state.NeedsUpgradeReward && !state.UpgradeRewardApplied
                && !await ApplyUpgradeRewardAsync(run, shared, state))
            {
                Block("AnselmUnfinishedProof could not apply upgrade reward.");
                return;
            }
            if (state.NeedsRemoveReward && !state.RemoveRewardApplied
                && !await ApplyRemoveRewardAsync(run, shared, state))
            {
                Block("AnselmUnfinishedProof could not apply remove reward.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"AnselmUnfinishedProof choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private static bool CommitPending(PhilosophyRunState shared, AnselmUnfinishedProofState state) =>
        ReferenceEquals(shared.AnselmUnfinishedProof, state)
        && shared.WesternJourney is { } journey
        && shared.PyrrhoReportedCrossing is { } pyrrho
        && AnselmUnfinishedProofFlow.TryCommitPending(state, journey, pyrrho,
            WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(AnselmUnfinishedProofState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AnselmUnfinishedProofState state)
    {
        string instanceId = state.InstanceId;
        AnselmProofStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return AnselmUnfinishedProofFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{AnselmUnfinishedProofFlow.StageKey(stage)}.options.{AnselmUnfinishedProofFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(AnselmProofAction action)
    {
        if (action == AnselmProofAction.AcceptBlankProofPage)
        {
            try { return HoverTipFactory.FromRelic<AnselmBlankProofPage>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureBlankProofPageGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<AnselmBlankProofPage>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<PyrrhoBridgeStaff>())
            ?? Owner.GetRelicById(ModelDb.GetId<SextusSuspendedScale>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<AnselmBlankProofPage>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<AnselmBlankProofPage>()) is not null;
    }

    private async Task<bool> ApplyUpgradeRewardAsync(RunState run, PhilosophyRunState shared,
        AnselmUnfinishedProofState state)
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

    private async Task<bool> ApplyRemoveRewardAsync(RunState run, PhilosophyRunState shared,
        AnselmUnfinishedProofState state)
    {
        if (Owner is null) return false;
        if (state.RemoveRewardApplied) return true;
        if (Owner.Deck.Cards.Any(c => c.IsRemovable))
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1);
            IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForRemoval(Owner, prefs);
            foreach (CardModel card in selected) await CardPileCmd.RemoveFromDeck(card);
        }
        state.RemoveRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private AnselmUnfinishedProofState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AnselmUnfinishedProof is { } state
            && shared.WesternJourney is { } journey
            && shared.PyrrhoReportedCrossing is { } pyrrho
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{AnselmUnfinishedProofState.QuestionAct}"
            && AnselmUnfinishedProofFlow.IsRouteConsistent(state, journey, pyrrho)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AnselmUnfinishedProofState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{AnselmUnfinishedProofFlow.DescriptionKey(state)}.description");
}
