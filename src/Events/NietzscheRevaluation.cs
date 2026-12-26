using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class NietzscheRevaluation : EventModel
{
    private const string LocalizationRoot = "NIETZSCHE_REVALUATION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.REVALUE_ALL_VALUES"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.GENEALOGY_EXPOSURE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_ROUSSEAU"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("NietzscheRevaluation cannot restore its saved event state.");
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
                Block("NietzscheRevaluation run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("NietzscheRevaluation saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("NietzscheRevaluation entry persistence is unknown."); return;
            }
            if (state.PendingAction != NietzscheRevaluationAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved NietzscheRevaluation choice remains blocked for recovery."); return;
            }
            if (state.GrantsPriceTag && !await EnsurePriceTagGrantedAsync())
            {
                Block("NietzscheRevaluation could not verify Recarved Price Tag replacement on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"NietzscheRevaluation entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(NietzscheRevaluationState expectedState, string expectedInstanceId,
        NietzscheRevaluationStage expectedStage, int expectedActionCount, NietzscheRevaluationAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("NietzscheRevaluation run state is unavailable."); return;
            }
            if (shared.NietzscheRevaluation is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != NietzscheRevaluationAction.None || state.Closed
                || !NietzscheRevaluationFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"NietzscheRevaluation prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"NietzscheRevaluation choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"NietzscheRevaluation committed choice persistence is unknown: {action}."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"NietzscheRevaluation choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, NietzscheRevaluationState state)
    {
        if (!ReferenceEquals(shared.NietzscheRevaluation, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsPriceTag = state.IsRedesigned && state.PendingAction is
            NietzscheRevaluationAction.ConfirmAct1PriceTag
            or NietzscheRevaluationAction.ConfirmAct2PriceTag
            or NietzscheRevaluationAction.ConfirmAct3PriceTag;
        if (!NietzscheRevaluationFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsPriceTag && !await EnsurePriceTagGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsurePriceTagGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>())
            ?? Owner.GetRelicById(ModelDb.GetId<SchopenhauerReturnReceipt>())
            ?? Owner.GetRelicById(ModelDb.GetId<SocratesBalanceWeight>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        NietzscheRecarvedPriceTag tag = (NietzscheRecarvedPriceTag)ModelDb.Relic<NietzscheRecarvedPriceTag>().ToMutable();
        await RelicCmd.Obtain(tag, Owner);
        return Owner.GetRelicById(ModelDb.GetId<NietzscheRecarvedPriceTag>()) is not null;
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 0;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.NietzscheRevaluation is { } state)
        {
            actIndex = state.IsRedesigned
                ? Math.Clamp(state.ActIndex, 1, 3) - 1
                : state.EdgeId switch
                {
                    "WESTERN_EDGE_120" => 1,
                    "WESTERN_EDGE_151" => 2,
                    _ => 0,
                };
        }
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(NietzscheRevaluationState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(NietzscheRevaluationState state)
    {
        string instanceId = state.InstanceId;
        NietzscheRevaluationStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return NietzscheRevaluationFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{NietzscheRevaluationFlow.StageKey(stage)}.options.{(state.EdgeId == "WESTERN_EDGE_151" && action == NietzscheRevaluationAction.KeepRousseau ? "KEEP_SCHOPENHAUER" : NietzscheRevaluationFlow.ActionKey(action))}",
                action is NietzscheRevaluationAction.ConfirmAct1PriceTag
                    or NietzscheRevaluationAction.ConfirmAct2PriceTag
                    or NietzscheRevaluationAction.ConfirmAct3PriceTag
                    ? HoverTipFactory.FromRelic<NietzscheRecarvedPriceTag>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private NietzscheRevaluationState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.NietzscheRevaluation is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == NietzscheRevaluationState.CompletionEdgeId
                    && state.ActIndex == 2
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1")
            && NietzscheRevaluationFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(NietzscheRevaluationState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{NietzscheRevaluationFlow.DescriptionKey(state)}.description");
}
