using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class SartreExistence : EventModel
{
    private const string LocalizationRoot = "SARTRE_EXISTENCE";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.EXISTENCE_PRECEDES_ESSENCE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.FREEDOM_IN_SITUATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_KIERKEGAARD"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("SartreExistence cannot restore its saved event state.");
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
                Block("SartreExistence run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("SartreExistence saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("SartreExistence entry persistence is unknown."); return;
            }
            if (state.PendingAction != SartreExistenceAction.None
                && (!CommitPending(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved SartreExistence choice remains blocked for recovery."); return;
            }
            if (state.GrantsUnsignedPass && !await EnsureUnsignedPassGrantedAsync())
            {
                Block("SartreExistence could not verify Unsigned Pass grant on resume."); return;
            }
            if (state.NeedsMaxHpReward && !state.MaxHpRewardApplied
                && !await ApplyMaxHpRewardAsync(run, shared, state))
            {
                Block("SartreExistence could not apply Max HP reward on resume."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SartreExistence entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(SartreExistenceState expectedState, string expectedInstanceId,
        SartreExistenceStage expectedStage, int expectedActionCount, SartreExistenceAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("SartreExistence run state is unavailable."); return;
            }
            if (shared.SartreExistence is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != SartreExistenceAction.None || state.Closed
                || !SartreExistenceFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SartreExistence prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !CommitPending(shared, state))
            {
                Block($"SartreExistence choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"SartreExistence committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsUnsignedPass && !await EnsureUnsignedPassGrantedAsync())
            {
                Block("SartreExistence could not grant Unsigned Pass."); return;
            }
            if (state.NeedsMaxHpReward && !state.MaxHpRewardApplied
                && !await ApplyMaxHpRewardAsync(run, shared, state))
            {
                Block("SartreExistence could not apply Max HP reward."); return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"SartreExistence choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private static bool CommitPending(PhilosophyRunState shared, SartreExistenceState state) =>
        ReferenceEquals(shared.SartreExistence, state) && shared.WesternJourney is { } journey
        && SartreExistenceFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run)
    {
        int actIndex = 1;
        if (PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SartreExistence is { } state)
            actIndex = state.IsRedesigned
                ? Math.Clamp(state.ActIndex, 1, 3) - 1
                : state.EdgeId == "WESTERN_EDGE_113" ? 2 : 1;
        return RouteEventMapBoundary.IsActiveEvent(run, this, actIndex);
    }

    private void ShowConfirmedState(SartreExistenceState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(SartreExistenceState state)
    {
        string instanceId = state.InstanceId;
        SartreExistenceStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return SartreExistenceFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{SartreExistenceFlow.StageKey(stage)}.options.{SartreExistenceFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(SartreExistenceAction action)
    {
        if (action is SartreExistenceAction.ConfirmAct2UnsignedPass or SartreExistenceAction.ConfirmAct3UnsignedPass)
        {
            try { return HoverTipFactory.FromRelic<SartreUnsignedPass>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private async Task<bool> EnsureUnsignedPassGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<SartreUnsignedPass>()) is not null) return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<KierkegaardBridgeVoucher>())
            ?? Owner.GetRelicById(ModelDb.GetId<SocratesBalanceWeight>());
        if (toRemove is not null) await RelicCmd.Remove(toRemove);
        await RelicCmd.Obtain(ModelDb.Relic<SartreUnsignedPass>().ToMutable(), Owner);
        return Owner.GetRelicById(ModelDb.GetId<SartreUnsignedPass>()) is not null;
    }

    private async Task<bool> ApplyMaxHpRewardAsync(RunState run, PhilosophyRunState shared,
        SartreExistenceState state)
    {
        if (state.MaxHpRewardApplied || Owner is null) return true;
        await CreatureCmd.GainMaxHp(Owner.Creature, SartreExistenceState.SituationMaxHpReward);
        state.MaxHpRewardApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private SartreExistenceState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.SartreExistence is { } state && shared.WesternJourney is { } journey
            && (state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
                || state.EdgeId == SartreExistenceState.CompletionEdgeId
                    && state.ActIndex == 1
                    && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
            && SartreExistenceFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(SartreExistenceState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{SartreExistenceFlow.DescriptionKey(state)}.description");

}
