using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class MerleauPontyBody : EventModel
{
    private const string LocalizationRoot = "MERLEAU_PONTY_BODY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.BODY_AS_SUBJECT"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.OBJECTIVE_BODY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_HUSSERL"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("MerleauPontyBody cannot restore its saved event state.");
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
                Block("MerleauPontyBody run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("MerleauPontyBody saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("MerleauPontyBody entry persistence is unknown."); return;
            }
            if (state.PendingAction != MerleauPontyBodyAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved MerleauPontyBody choice remains blocked for recovery."); return;
            }
            if (state.GrantsBlindCane && !await EnsureBlindCaneGrantedAsync())
            {
                Block("MerleauPontyBody could not verify Blind Cane replacement on resume."); return;
            }
            if (state.GrantsContrastHeal && !await EnsureContrastHealAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"MerleauPontyBody entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(MerleauPontyBodyState expectedState, string expectedInstanceId,
        MerleauPontyBodyStage expectedStage, int expectedActionCount, MerleauPontyBodyAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("MerleauPontyBody run state is unavailable."); return;
            }
            if (shared.MerleauPontyBody is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != MerleauPontyBodyAction.None || state.Closed
                || !MerleauPontyBodyFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MerleauPontyBody prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"MerleauPontyBody choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MerleauPontyBody committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsContrastHeal && !await EnsureContrastHealAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"MerleauPontyBody choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, MerleauPontyBodyState state)
    {
        if (!ReferenceEquals(shared.MerleauPontyBody, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsCane = state.IsRedesigned && state.PendingAction == MerleauPontyBodyAction.ConfirmBodyPerception;
        if (!MerleauPontyBodyFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsCane && !await EnsureBlindCaneGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureBlindCaneGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<MerleauPontyBlindCane>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<DescartesThinkingLens>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        MerleauPontyBlindCane cane = (MerleauPontyBlindCane)ModelDb.Relic<MerleauPontyBlindCane>().ToMutable();
        await RelicCmd.Obtain(cane, Owner);
        return Owner.GetRelicById(ModelDb.GetId<MerleauPontyBlindCane>()) is not null;
    }

    private async Task<bool> EnsureContrastHealAppliedAsync(RunState run, PhilosophyRunState shared, MerleauPontyBodyState state)
    {
        if (state.HealApplied || Owner is null) return true;
        await CreatureCmd.Heal(Owner.Creature, MerleauPontyBodyState.ContrastHealAmount);
        state.HealApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MerleauPontyBody is { } state)
            actIndex = Math.Max(0, state.ActIndex - 1);
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(MerleauPontyBodyState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(MerleauPontyBodyState state)
    {
        string instanceId = state.InstanceId;
        MerleauPontyBodyStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return MerleauPontyBodyFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{MerleauPontyBodyFlow.StageKey(stage)}.options.{MerleauPontyBodyFlow.ActionKey(action)}",
                action == MerleauPontyBodyAction.ConfirmBodyPerception
                    ? HoverTipFactory.FromRelic<MerleauPontyBlindCane>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private MerleauPontyBodyState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MerleauPontyBody is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2" && state.ActIndex == 1)
            && MerleauPontyBodyFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(MerleauPontyBodyState state)
    {
        string key = state.IsRedesigned && state.Stage == MerleauPontyBodyStage.RedesignedA
            ? (state.ActIndex == 2 ? "REDESIGNED_A_ACT2" : "REDESIGNED_A_ACT3")
            : MerleauPontyBodyFlow.DescriptionKey(state);
        return L10NLookup($"{LocalizationRoot}.pages.{key}.description");
    }

}
