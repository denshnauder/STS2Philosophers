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

public sealed class LeviStraussMyth : EventModel
{
    private const string LocalizationRoot = "LEVI_STRAUSS_MYTH";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.STRUCTURAL_READING"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.HISTORICAL_READING"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_SAUSSURE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("LeviStraussMyth cannot restore its saved event state.");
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
                Block("LeviStraussMyth run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("LeviStraussMyth saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("LeviStraussMyth entry persistence is unknown."); return;
            }
            if (state.PendingAction != LeviStraussMythAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved LeviStraussMyth choice remains blocked for recovery."); return;
            }
            if (state.GrantsWovenSpline && !await EnsureWovenSplineGrantedAsync())
            {
                Block("LeviStraussMyth could not verify Woven Spline replacement on resume."); return;
            }
            if (state.GrantsColorlessCard && !state.ColorlessRewardResolved)
            {
                await EnsureColorlessRewardResolvedAsync(state);
                await RouteEventMapBoundary.PersistEventAsync(run, shared);
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"LeviStraussMyth entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(LeviStraussMythState expectedState, string expectedInstanceId,
        LeviStraussMythStage expectedStage, int expectedActionCount, LeviStraussMythAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("LeviStraussMyth run state is unavailable."); return;
            }
            if (shared.LeviStraussMyth is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != LeviStraussMythAction.None || state.Closed
                || !LeviStraussMythFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LeviStraussMyth prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"LeviStraussMyth choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LeviStraussMyth committed choice persistence is unknown: {action}."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"LeviStraussMyth choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, LeviStraussMythState state)
    {
        if (!ReferenceEquals(shared.LeviStraussMyth, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsSpline = state.IsRedesigned && state.PendingAction is
            LeviStraussMythAction.ConfirmAct2Structure or LeviStraussMythAction.ConfirmAct3Structure;
        bool grantsColorless = state.IsRedesigned && state.PendingAction is
            LeviStraussMythAction.ConfirmAct2History or LeviStraussMythAction.ConfirmAct3History;
        if (!LeviStraussMythFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsSpline && !await EnsureWovenSplineGrantedAsync())
            return false;
        if (grantsColorless)
            await EnsureColorlessRewardResolvedAsync(state);
        return true;
    }

    private async Task<bool> EnsureWovenSplineGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<LeviStraussWovenSpline>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<SaussureContrastType>())
            ?? Owner.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        LeviStraussWovenSpline spline = (LeviStraussWovenSpline)ModelDb.Relic<LeviStraussWovenSpline>().ToMutable();
        await RelicCmd.Obtain(spline, Owner);
        return Owner.GetRelicById(ModelDb.GetId<LeviStraussWovenSpline>()) is not null;
    }

    private async Task EnsureColorlessRewardResolvedAsync(LeviStraussMythState state)
    {
        if (Owner?.RunState is not RunState run || state.ColorlessRewardResolved) return;
        state.ColorlessRewardResolved = true;
        try
        {
            List<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>().AllCards
                .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                .ToList();
            if (pool.Count == 0) return;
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
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] LeviStraussMyth colorless card reward failed: {exception}");
        }
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.LeviStraussMyth is { } state)
            actIndex = Math.Max(0, state.ActIndex - 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(LeviStraussMythState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(LeviStraussMythState state)
    {
        string instanceId = state.InstanceId;
        LeviStraussMythStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return LeviStraussMythFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{LeviStraussMythFlow.StageKey(stage)}.options.{LeviStraussMythFlow.ActionKey(action)}",
                action is LeviStraussMythAction.ConfirmAct2Structure or LeviStraussMythAction.ConfirmAct3Structure
                    ? HoverTipFactory.FromRelic<LeviStraussWovenSpline>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private LeviStraussMythState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.LeviStraussMyth is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2" && state.ActIndex == 1)
            && LeviStraussMythFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(LeviStraussMythState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{LeviStraussMythFlow.DescriptionKey(state)}.description");
}
