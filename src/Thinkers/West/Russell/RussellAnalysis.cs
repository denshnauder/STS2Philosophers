using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class RussellAnalysis : EventModel
{
    private const string LocalizationRoot = "RUSSELL_ANALYSIS";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DEFINITE_DESCRIPTION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.LOGICAL_ATOMISM"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_FREGE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("RussellAnalysis cannot restore its saved event state.");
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
                Block("RussellAnalysis run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("RussellAnalysis saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("RussellAnalysis entry persistence is unknown."); return;
            }
            if (state.PendingAction != RussellAnalysisAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved RussellAnalysis choice remains blocked for recovery."); return;
            }
            if (state.GrantedBadgeVariant is { } variant && !await EnsureDefiniteBadgeGrantedAsync(variant))
            {
                Block("RussellAnalysis could not verify Definite Badge replacement on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"RussellAnalysis entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(RussellAnalysisState expectedState, string expectedInstanceId,
        RussellAnalysisStage expectedStage, int expectedActionCount, RussellAnalysisAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("RussellAnalysis run state is unavailable."); return;
            }
            if (shared.RussellAnalysis is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != RussellAnalysisAction.None || state.Closed
                || !RussellAnalysisFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"RussellAnalysis prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"RussellAnalysis choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"RussellAnalysis committed choice persistence is unknown: {action}."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"RussellAnalysis choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, RussellAnalysisState state)
    {
        if (!ReferenceEquals(shared.RussellAnalysis, state) || shared.WesternJourney is not { } journey)
            return false;
        RussellDefiniteBadgeVariant? variant = state.IsRedesigned ? state.PendingAction switch
        {
            RussellAnalysisAction.ConfirmAct2Description or RussellAnalysisAction.ConfirmAct3Description =>
                RussellDefiniteBadgeVariant.DefiniteDescription,
            RussellAnalysisAction.ConfirmAct2Atomism or RussellAnalysisAction.ConfirmAct3Atomism =>
                RussellDefiniteBadgeVariant.LogicalAtomism,
            _ => null,
        } : null;
        if (!RussellAnalysisFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (variant is { } v && !await EnsureDefiniteBadgeGrantedAsync(v))
            return false;
        return true;
    }

    private async Task<bool> EnsureDefiniteBadgeGrantedAsync(RussellDefiniteBadgeVariant variant)
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<RussellDefiniteBadge>()) is RussellDefiniteBadge existing)
        {
            existing.ConfigureVariant(variant);
            return true;
        }
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<FregeTwinStarTag>())
            ?? Owner.GetRelicById(ModelDb.GetId<OckhamNameScraper>())
            ?? Owner.GetRelicById(ModelDb.GetId<GorgiasSealedWaxStamp>())
            ?? Owner.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        RussellDefiniteBadge badge = (RussellDefiniteBadge)ModelDb.Relic<RussellDefiniteBadge>().ToMutable();
        badge.ConfigureVariant(variant);
        await RelicCmd.Obtain(badge, Owner);
        return Owner.GetRelicById(ModelDb.GetId<RussellDefiniteBadge>()) is not null;
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.RussellAnalysis is { } state)
            actIndex = Math.Max(0, state.ActIndex - 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(RussellAnalysisState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(RussellAnalysisState state)
    {
        string instanceId = state.InstanceId;
        RussellAnalysisStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return RussellAnalysisFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{RussellAnalysisFlow.StageKey(stage)}.options.{RussellAnalysisFlow.ActionKey(action)}",
                action is RussellAnalysisAction.ConfirmAct2Description or RussellAnalysisAction.ConfirmAct2Atomism
                    or RussellAnalysisAction.ConfirmAct3Description or RussellAnalysisAction.ConfirmAct3Atomism
                    ? HoverTipFactory.FromRelic<RussellDefiniteBadge>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private RussellAnalysisState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.RussellAnalysis is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2" && state.ActIndex == 1)
            && RussellAnalysisFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(RussellAnalysisState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{RussellAnalysisFlow.DescriptionKey(state)}.description");
}
