using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class DeleuzeDifference : EventModel
{
    private const string LocalizationRoot = "DELEUZE_DIFFERENCE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DIFFERENCE_REPETITION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.RHIZOME"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_SCHELLING"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("DeleuzeDifference cannot restore its saved event state.");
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
                Block("DeleuzeDifference run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("DeleuzeDifference saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("DeleuzeDifference entry persistence is unknown."); return;
            }
            if (state.PendingAction != DeleuzeDifferenceAction.None
                && (!await CommitPendingAsync(run, shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved DeleuzeDifference choice remains blocked for recovery."); return;
            }
            if (state.GrantsRhizomeMap && !await EnsureRhizomeMapGrantedAsync())
            {
                Block("DeleuzeDifference could not verify Rhizome Map grant on resume."); return;
            }
            if (state.NeedsColorlessReward && !await EnsureColorlessRewardResolvedAsync(run, shared, state))
            {
                Block("DeleuzeDifference could not complete colorless card reward on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DeleuzeDifference entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(DeleuzeDifferenceState expectedState, string expectedInstanceId,
        DeleuzeDifferenceStage expectedStage, int expectedActionCount, DeleuzeDifferenceAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("DeleuzeDifference run state is unavailable."); return;
            }
            if (shared.DeleuzeDifference is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != DeleuzeDifferenceAction.None || state.Closed
                || !DeleuzeDifferenceFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DeleuzeDifference prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"DeleuzeDifference choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DeleuzeDifference committed choice persistence is unknown: {action}."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DeleuzeDifference choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, DeleuzeDifferenceState state)
    {
        if (!ReferenceEquals(shared.DeleuzeDifference, state)) return false;
        if (state.IsRedesigned)
        {
            if (!DeleuzeDifferenceFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsRhizomeMap && !await EnsureRhizomeMapGrantedAsync()) return false;
            if (state.NeedsColorlessReward && !await EnsureColorlessRewardResolvedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureRhizomeMapGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<DeleuzeRhizomeMap>().Any())
        {
            foreach (RelicModel old in Owner.Relics.Where(r => r is SchellingSproutingMold or SpinozaGrindingFrame).ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.Where(r => r is SchellingSproutingMold or SpinozaGrindingFrame).ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<DeleuzeRhizomeMap>(Owner);
        return Owner.Relics.OfType<DeleuzeRhizomeMap>().Any();
    }

    private async Task<bool> EnsureColorlessRewardResolvedAsync(RunState run, PhilosophyRunState shared, DeleuzeDifferenceState state)
    {
        if (Owner is null || state.ColorlessRewardResolved) return true;
        state.ColorlessRewardResolved = true;
        try
        {
            List<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>().AllCards
                .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                .ToList();
            if (pool.Count > 0)
            {
                List<CardModel> choices = [];
                int count = Math.Min(3, pool.Count);
                for (int i = 0; i < count; i++)
                {
                    int idx = run.Rng.Niche.NextInt(pool.Count);
                    CardModel canonical = pool[idx];
                    pool.RemoveAt(idx);
                    choices.Add(run.CreateCard(canonical, Owner));
                }
                var prefs = new CardSelectorPrefs(
                    new LocString("events", $"{LocalizationRoot}.colorlessSelectionPrompt"), 1);
                CardModel? picked = (await CardSelectCmd.FromSimpleGrid(
                    new BlockingPlayerChoiceContext(), choices, Owner, prefs)).FirstOrDefault();
                if (picked is not null)
                    await CardPileCmd.Add(picked, PileType.Deck);
            }
        }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] DeleuzeDifference colorless card reward failed: {exception}");
        }
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, DeleuzeDifferenceState state) =>
        ReferenceEquals(shared.DeleuzeDifference, state) && shared.WesternJourney is { } journey
        && DeleuzeDifferenceFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(DeleuzeDifferenceState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(DeleuzeDifferenceState state)
    {
        string instanceId = state.InstanceId;
        DeleuzeDifferenceStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return DeleuzeDifferenceFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{DeleuzeDifferenceFlow.StageKey(stage)}.options.{DeleuzeDifferenceFlow.ActionKey(action)}",
                action == DeleuzeDifferenceAction.TakeRhizomeMap
                    ? HoverTipFactory.FromRelicExcludingItself<DeleuzeRhizomeMap>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private DeleuzeDifferenceState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.DeleuzeDifference is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3")
        {
            if (state.IsRedesigned)
                return state.IsUsable() ? state : null;
            if (shared.WesternJourney is { } journey
                && DeleuzeDifferenceFlow.IsRouteConsistent(state, journey))
                return state;
        }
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(DeleuzeDifferenceState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{DeleuzeDifferenceFlow.DescriptionKey(state)}.description");
}
