using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

// Rawls's act-three fixed room.
// Version 2 (ENC-231): Blind ration distribution with two independent openings
// (Kant Act 2 Gate Rule vs Mill from Bentham with Balance Weight) and optional
// 【遮名布】 (RawlsVeilCloth) on Page B.
// Version 1: Legacy travel-subsidy rule scene preserved for old saves.
public sealed class RawlsPosition : EventModel
{
    private const string LocalizationRoot = "RAWLS_POSITION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.BLIND_RATION_SACKS_KANT.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.BLIND_RATION_SACKS.options.CHOOSE_COLDEST_PARAPET"),
            L10NLookup($"{LocalizationRoot}.pages.BLIND_RATION_SACKS.options.CHOOSE_DIFFERENCE_PROVISO"),
            L10NLookup($"{LocalizationRoot}.pages.BLIND_RATION_SACKS.options.CHOOSE_OPEN_DRAW"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("RawlsPosition cannot restore its saved event state.");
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
                Block("RawlsPosition run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("RawlsPosition saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("RawlsPosition entry persistence is unknown."); return;
            }
            if (state.PendingAction != RawlsPositionAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved RawlsPosition choice remains blocked for recovery."); return;
            }
            if (state.GrantsVeilCloth && !await EnsureVeilClothGrantedAsync(state))
            {
                Block("RawlsPosition could not verify Veil Cloth replacement on resume."); return;
            }
            if (!await ApplyAmendCostAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"RawlsPosition entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(RawlsPositionState expectedState, string expectedInstanceId,
        RawlsPositionStage expectedStage, int expectedActionCount, RawlsPositionAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("RawlsPosition run state is unavailable."); return;
            }
            if (shared.RawlsPosition is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != RawlsPositionAction.None || state.Closed
                || !RawlsPositionFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"RawlsPosition prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"RawlsPosition choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"RawlsPosition committed choice persistence is unknown: {action}."); return;
            }
            if (!await ApplyAmendCostAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"RawlsPosition choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, RawlsPositionState state)
    {
        if (!ReferenceEquals(shared.RawlsPosition, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsVeil = state.IsRedesigned && state.PendingAction == RawlsPositionAction.GuaranteeMinimum;
        if (!RawlsPositionFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsVeil && !await EnsureVeilClothGrantedAsync(state))
            return false;
        return true;
    }

    private async Task<bool> EnsureVeilClothGrantedAsync(RawlsPositionState state)
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<RawlsVeilCloth>()) is not null)
            return true;

        RelicModel? toRemove = state.OpeningSource switch
        {
            RawlsOpeningSource.KantInstitutions => Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>()),
            RawlsOpeningSource.MillBentham => Owner.GetRelicById(ModelDb.GetId<MillFurnaceOrderStub>())
                ?? Owner.GetRelicById(ModelDb.GetId<BenthamUtilityBoard>())
                ?? Owner.GetRelicById(ModelDb.GetId<SocratesBalanceWeight>()),
            _ => null,
        };
        toRemove ??= Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>())
            ?? Owner.GetRelicById(ModelDb.GetId<MillFurnaceOrderStub>())
            ?? Owner.GetRelicById(ModelDb.GetId<BenthamUtilityBoard>())
            ?? Owner.GetRelicById(ModelDb.GetId<SocratesBalanceWeight>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);

        RawlsVeilCloth cloth = (RawlsVeilCloth)ModelDb.Relic<RawlsVeilCloth>().ToMutable();
        await RelicCmd.Obtain(cloth, Owner);
        return Owner.GetRelicById(ModelDb.GetId<RawlsVeilCloth>()) is not null;
    }

    private static int ActiveActIndex(RunState run) =>
        PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) && shared?.RawlsPosition is { } state
            ? Math.Clamp(state.ActIndex, 1, 3) - 1 : 2;

    private bool IsActiveRoom(RunState run) =>
        RouteEventMapBoundary.IsActiveEvent(run, this, ActiveActIndex(run));

    private async Task<bool> ApplyAmendCostAsync(RunState run, PhilosophyRunState shared, RawlsPositionState state)
    {
        if (state.IsRedesigned || state.Stage != RawlsPositionStage.ResultAmended) return true;
        EventGoldCostOutcome outcome = await EventGoldCostProtocol.ApplyAsync(
            state,
            () => Owner is null ? null : (decimal?)Owner.Gold,
            async () => await PlayerCmd.LoseGold(state.Cost, Owner!, GoldLossType.Spent),
            () => RouteEventMapBoundary.PersistEventAsync(run, shared));
        switch (outcome)
        {
            case EventGoldCostOutcome.OwnerUnavailable:
                Block("The RawlsPosition amendment has no owner to charge.");
                return false;
            case EventGoldCostOutcome.PersistenceUnknown:
                Block("The RawlsPosition amendment cost persistence is unknown.");
                return false;
            default:
                return true;
        }
    }

    private void ShowConfirmedState(RawlsPositionState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(RawlsPositionState state)
    {
        string instanceId = state.InstanceId;
        RawlsPositionStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        // Reopening the scheme for everyone is only offered when the player can
        // pay for it (legacy Version 1).
        bool canAmend = stage != RawlsPositionStage.RuleFrozen
            || Owner is null || Owner.Gold >= RawlsPositionState.AmendGoldCost;
        return RawlsPositionFlow.Options(stage)
            .Where(action => action != RawlsPositionAction.AmendUniversally || canAmend)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{RawlsPositionFlow.StageKey(stage)}.options.{RawlsPositionFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(RawlsPositionAction action)
    {
        if (action == RawlsPositionAction.GuaranteeMinimum)
        {
            try
            {
                return HoverTipFactory.FromRelic<RawlsVeilCloth>();
            }
            catch
            {
                return Array.Empty<IHoverTip>();
            }
        }
        return Array.Empty<IHoverTip>();
    }

    private RawlsPositionState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.RawlsPosition is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && RawlsPositionFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(RawlsPositionState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{RawlsPositionFlow.DescriptionKey(state)}.description");
}
