using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class SaussureSign : EventModel
{
    private const string LocalizationRoot = "SAUSSURE_SIGN";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.LANGUAGE_PAROLE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.SIGN_ARBITRARY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_ARISTOTLE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("SaussureSign cannot restore its saved event state.");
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
                Block("SaussureSign run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("SaussureSign saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("SaussureSign entry persistence is unknown."); return;
            }
            if (state.PendingAction != SaussureSignAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved SaussureSign choice remains blocked for recovery."); return;
            }
            if (state.GrantsContrastType && !await EnsureContrastTypeGrantedAsync())
            {
                Block("SaussureSign could not verify Contrast Type replacement on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SaussureSign entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(SaussureSignState expectedState, string expectedInstanceId,
        SaussureSignStage expectedStage, int expectedActionCount, SaussureSignAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("SaussureSign run state is unavailable."); return;
            }
            if (shared.SaussureSign is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != SaussureSignAction.None || state.Closed
                || !SaussureSignFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SaussureSign prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"SaussureSign choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SaussureSign committed choice persistence is unknown: {action}."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SaussureSign choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, SaussureSignState state)
    {
        if (!ReferenceEquals(shared.SaussureSign, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsRelic = state.IsRedesigned && state.PendingAction is
            SaussureSignAction.ConfirmAct1Contrast or SaussureSignAction.ConfirmAct2Contrast;
        if (!SaussureSignFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsRelic && !await EnsureContrastTypeGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureContrastTypeGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<SaussureContrastType>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        SaussureContrastType relic = (SaussureContrastType)ModelDb.Relic<SaussureContrastType>().ToMutable();
        await RelicCmd.Obtain(relic, Owner);
        return Owner.GetRelicById(ModelDb.GetId<SaussureContrastType>()) is not null;
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 0;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SaussureSign is { } state)
            actIndex = Math.Max(0, state.ActIndex - 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(SaussureSignState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(SaussureSignState state)
    {
        string instanceId = state.InstanceId;
        SaussureSignStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return SaussureSignFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{SaussureSignFlow.StageKey(stage)}.options.{SaussureSignFlow.ActionKey(action)}",
                action is SaussureSignAction.ConfirmAct1Contrast or SaussureSignAction.ConfirmAct2Contrast
                    ? HoverTipFactory.FromRelic<SaussureContrastType>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private SaussureSignState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SaussureSign is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:1" && state.ActIndex == 2)
            && SaussureSignFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(SaussureSignState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{SaussureSignFlow.DescriptionKey(state)}.description");
}
