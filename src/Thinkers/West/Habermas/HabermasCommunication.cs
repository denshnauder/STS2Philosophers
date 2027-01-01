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

public sealed class HabermasCommunication : EventModel
{
    private const string LocalizationRoot = "HABERMAS_COMMUNICATION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.COMMUNICATIVE_ACTION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DISCOURSE_ETHICS"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_HORKHEIMER"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("HabermasCommunication cannot restore its saved event state.");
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
                Block("HabermasCommunication run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("HabermasCommunication saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("HabermasCommunication entry persistence is unknown."); return;
            }
            if (state.PendingAction != HabermasCommunicationAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved HabermasCommunication choice remains blocked for recovery."); return;
            }
            if (state.GrantsCouncilPlacard && !await EnsureCouncilPlacardGrantedAsync())
            {
                Block("HabermasCommunication could not verify Council Placard replacement on resume."); return;
            }
            if (state.GrantsColorlessCard && !state.ColorlessRewardResolved)
            {
                await EnsureColorlessRewardResolvedAsync(state);
                if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
                {
                    Block("HabermasCommunication colorless reward persistence is unknown."); return;
                }
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HabermasCommunication entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(HabermasCommunicationState expectedState, string expectedInstanceId,
        HabermasCommunicationStage expectedStage, int expectedActionCount, HabermasCommunicationAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("HabermasCommunication run state is unavailable."); return;
            }
            if (shared.HabermasCommunication is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != HabermasCommunicationAction.None || state.Closed
                || !HabermasCommunicationFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HabermasCommunication prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"HabermasCommunication choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"HabermasCommunication committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsColorlessCard && !state.ColorlessRewardResolved)
            {
                await EnsureColorlessRewardResolvedAsync(state);
                if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
                {
                    Block("HabermasCommunication colorless reward persistence is unknown."); return;
                }
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"HabermasCommunication choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, HabermasCommunicationState state)
    {
        if (!ReferenceEquals(shared.HabermasCommunication, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsPlacard = state.IsRedesigned && state.PendingAction == HabermasCommunicationAction.ConfirmCouncilPlacard;
        if (!HabermasCommunicationFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsPlacard && !await EnsureCouncilPlacardGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureCouncilPlacardGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<HabermasCouncilPlacard>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<HorkheimerPunchCard>())
            ?? Owner.GetRelicById(ModelDb.GetId<MarxLaborLedger>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        HabermasCouncilPlacard placard = (HabermasCouncilPlacard)ModelDb.Relic<HabermasCouncilPlacard>().ToMutable();
        await RelicCmd.Obtain(placard, Owner);
        return Owner.GetRelicById(ModelDb.GetId<HabermasCouncilPlacard>()) is not null;
    }

    private async Task EnsureColorlessRewardResolvedAsync(HabermasCommunicationState state)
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
            Log.Error($"[STS2Philosophers] HabermasCommunication colorless card reward failed: {exception}");
        }
    }

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(HabermasCommunicationState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(HabermasCommunicationState state)
    {
        string instanceId = state.InstanceId;
        HabermasCommunicationStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return HabermasCommunicationFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{HabermasCommunicationFlow.StageKey(stage)}.options.{HabermasCommunicationFlow.ActionKey(action)}",
                action == HabermasCommunicationAction.ConfirmCouncilPlacard
                    ? HoverTipFactory.FromRelic<HabermasCouncilPlacard>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private HabermasCommunicationState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.HabermasCommunication is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && HabermasCommunicationFlow.IsRouteConsistent(state, journey)) return state;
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

    private LocString PageDescription(HabermasCommunicationState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{HabermasCommunicationFlow.DescriptionKey(state)}.description");
}
