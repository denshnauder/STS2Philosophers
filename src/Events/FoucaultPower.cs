using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class FoucaultPower : EventModel
{
    private const string LocalizationRoot = "FOUCAULT_POWER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.POWER_KNOWLEDGE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DISCIPLINE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_NIETZSCHE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("FoucaultPower cannot restore its saved event state.");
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
                Block("FoucaultPower run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("FoucaultPower saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("FoucaultPower entry persistence is unknown."); return;
            }
            if (state.PendingAction != FoucaultPowerAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved FoucaultPower choice remains blocked for recovery."); return;
            }
            if (state.GrantsPeephole && !await EnsurePeepholeGrantedAsync())
            {
                Block("FoucaultPower could not verify Peephole replacement on resume."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"FoucaultPower entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(FoucaultPowerState expectedState, string expectedInstanceId,
        FoucaultPowerStage expectedStage, int expectedActionCount, FoucaultPowerAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("FoucaultPower run state is unavailable."); return;
            }
            if (shared.FoucaultPower is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != FoucaultPowerAction.None || state.Closed
                || !FoucaultPowerFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"FoucaultPower prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"FoucaultPower choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"FoucaultPower committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckRemoval && !await EnsureDeckRemovalAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"FoucaultPower choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, FoucaultPowerState state)
    {
        if (!ReferenceEquals(shared.FoucaultPower, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsPeephole = state.IsRedesigned && state.PendingAction is
            FoucaultPowerAction.ConfirmAct2Peephole
            or FoucaultPowerAction.ConfirmAct3Peephole;
        if (!FoucaultPowerFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsPeephole && !await EnsurePeepholeGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsurePeepholeGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<FoucaultPeephole>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>())
            ?? Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        FoucaultPeephole peephole = (FoucaultPeephole)ModelDb.Relic<FoucaultPeephole>().ToMutable();
        await RelicCmd.Obtain(peephole, Owner);
        return Owner.GetRelicById(ModelDb.GetId<FoucaultPeephole>()) is not null;
    }

    private async Task<bool> EnsureDeckRemovalAppliedAsync(RunState run, PhilosophyRunState shared, FoucaultPowerState state)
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
            && shared?.FoucaultPower is { } state)
            actIndex = Math.Max(0, state.ActIndex - 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(FoucaultPowerState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(FoucaultPowerState state)
    {
        string instanceId = state.InstanceId;
        FoucaultPowerStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return FoucaultPowerFlow.VisibleOptions(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{FoucaultPowerFlow.StageKey(stage)}.options.{FoucaultPowerFlow.ActionKey(action)}",
                action is FoucaultPowerAction.ConfirmAct2Peephole
                    or FoucaultPowerAction.ConfirmAct3Peephole
                    ? HoverTipFactory.FromRelic<FoucaultPeephole>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private FoucaultPowerState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.FoucaultPower is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2" && state.ActIndex == 1)
            && FoucaultPowerFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(FoucaultPowerState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{FoucaultPowerFlow.DescriptionKey(state)}.description");
}
