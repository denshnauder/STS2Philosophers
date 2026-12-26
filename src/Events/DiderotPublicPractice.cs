using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class DiderotPublicPractice : EventModel
{
    private const string LocalizationRoot = "DIDEROT_PUBLIC_PRACTICE";
    private const string PageRoot = "DIDEROT_PRACTICE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{PageRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{PageRoot}.pages.INVITATION.options.COLLECT_INTO_SYSTEM"),
            L10NLookup($"{PageRoot}.pages.INVITATION.options.KEEP_SAMPLE"),
            L10NLookup($"{PageRoot}.pages.INVITATION.options.REFUSE_SUMMARY"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("DiderotPublicPractice cannot restore its saved event state.");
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
                Block("DiderotPublicPractice run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("DiderotPublicPractice saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("DiderotPublicPractice entry persistence is unknown."); return;
            }
            if (state.PendingAction != DiderotPracticeAction.None)
            {
                if (!DiderotPracticeFlow.Options(state.Stage).Contains(state.PendingAction))
                {
                    Block("The saved DiderotPublicPractice choice no longer fits its page."); return;
                }
                bool grantsLooseleaf = state.IsRedesigned && state.PendingAction == DiderotPracticeAction.ConfirmWorkshopLooseleaf;
                DiderotPracticeFlow.Apply(state, state.PendingAction);
                state.PendingAction = DiderotPracticeAction.None;
                if (grantsLooseleaf && !await EnsureWorkshopLooseleafGrantedAsync())
                {
                    Block("DiderotPublicPractice could not verify Workshop Looseleaf on resume."); return;
                }
                if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
                {
                    Block("DiderotPublicPractice recovered choice persistence is unknown."); return;
                }
            }
            if (state.GrantsWorkshopLooseleaf && !await EnsureWorkshopLooseleafGrantedAsync())
            {
                Block("DiderotPublicPractice could not verify Workshop Looseleaf on resume."); return;
            }
            if (state.GrantsDeckUpgrade && !await EnsureDeckUpgradeAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DiderotPublicPractice entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(DiderotPracticeState expectedState, string expectedInstanceId,
        DiderotPracticeStage expectedStage, int expectedActionCount, DiderotPracticeAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("DiderotPublicPractice run state is unavailable."); return;
            }
            if (shared.DiderotPublicPractice is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != DiderotPracticeAction.None || state.Closed
                || !DiderotPracticeFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DiderotPublicPractice prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !ReferenceEquals(shared.DiderotPublicPractice, state))
            {
                Block($"DiderotPublicPractice choice could not commit: {action}."); return;
            }
            bool grantsLooseleaf = state.IsRedesigned && action == DiderotPracticeAction.ConfirmWorkshopLooseleaf;
            DiderotPracticeFlow.Apply(state, action);
            if (grantsLooseleaf && !await EnsureWorkshopLooseleafGrantedAsync())
            {
                Block("DiderotPublicPractice could not grant Workshop Looseleaf."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"DiderotPublicPractice committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckUpgrade && !await EnsureDeckUpgradeAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"DiderotPublicPractice choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> EnsureWorkshopLooseleafGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<DiderotWorkshopLooseleaf>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<BaconCounterexampleBox>())
            ?? Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        DiderotWorkshopLooseleaf looseleaf = (DiderotWorkshopLooseleaf)ModelDb.Relic<DiderotWorkshopLooseleaf>().ToMutable();
        await RelicCmd.Obtain(looseleaf, Owner);
        return Owner.GetRelicById(ModelDb.GetId<DiderotWorkshopLooseleaf>()) is not null;
    }

    private async Task<bool> EnsureDeckUpgradeAppliedAsync(RunState run, PhilosophyRunState shared, DiderotPracticeState state)
    {
        if (state.UpgradeApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
        foreach (CardModel card in selected)
        {
            if (card.IsUpgradable) CardCmd.Upgrade(card);
        }
        state.UpgradeApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static int ActiveActIndex() => 1;

    private bool IsActiveRoom(RunState run) =>
        RouteEventMapBoundary.IsActiveEvent(run, this, ActiveActIndex());

    private void ShowConfirmedState(DiderotPracticeState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(DiderotPracticeState state)
    {
        string instanceId = state.InstanceId;
        DiderotPracticeStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return DiderotPracticeFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{PageRoot}.pages.{DiderotPracticeFlow.StageKey(stage)}.options.{DiderotPracticeFlow.ActionKey(action)}",
                action == DiderotPracticeAction.ConfirmWorkshopLooseleaf
                    ? HoverTipFactory.FromRelic<DiderotWorkshopLooseleaf>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private DiderotPracticeState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.DiderotPublicPractice is { } state
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2"
                || state.InstanceId == $"VOLTAIRE_PUBLIC_CRITIQUE:{run.Rng.Seed}:2")) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(DiderotPracticeState state) =>
        L10NLookup($"{PageRoot}.pages.{DiderotPracticeFlow.StageKey(state.Stage)}.description");
}
