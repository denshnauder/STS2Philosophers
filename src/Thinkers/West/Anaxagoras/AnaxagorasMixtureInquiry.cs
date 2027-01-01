using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class AnaxagorasMixtureInquiry : EventModel
{
    private const string LocalizationRoot = "ANAXAGORAS_MIXTURE_INQUIRY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(AnaxagorasMixtureInquiryStage.Invitation);

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.ACCEPT_INVITATION"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.DECLINE_INVITATION"),
        };

    // A disabled option keeps the native event open while its awaited start hook
    // confirms the saved room and any pending choice before exposing actions.
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("AnaxagorasMixtureInquiry cannot restore its saved event state.");
            return;
        }
        SetEventState(PageDescription(state.Stage), LockedOptions());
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
                Block("AnaxagorasMixtureInquiry run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AnaxagorasMixtureInquiry saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AnaxagorasMixtureInquiry entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AnaxagorasMixtureInquiryAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AnaxagorasMixtureInquiry choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsMixtureVial && !await EnsureMixtureVialGrantedAsync())
            {
                Block("AnaxagorasMixtureInquiry could not verify Mixture Vial grant on resume.");
                return;
            }
            if (state.NeedsMaxHpReward && !await EnsureMaxHpAppliedAsync(run, shared, state))
            {
                Block("AnaxagorasMixtureInquiry could not apply Max HP reward on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AnaxagorasMixtureInquiry entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(AnaxagorasMixtureInquiryState expectedState, string expectedInstanceId,
        AnaxagorasMixtureInquiryStage expectedStage, int expectedActionCount, AnaxagorasMixtureInquiryAction action)
    {
        // Reject an obsolete button before acquiring a gate or touching native run state.
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("AnaxagorasMixtureInquiry run state is unavailable.");
                return;
            }
            if (shared.AnaxagorasMixtureInquiry is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AnaxagorasMixtureInquiryAction.None || state.Closed
                || !AnaxagorasMixtureInquiryFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnaxagorasMixtureInquiry prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"AnaxagorasMixtureInquiry choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AnaxagorasMixtureInquiry committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AnaxagorasMixtureInquiry choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, AnaxagorasMixtureInquiryState state)
    {
        if (!ReferenceEquals(shared.AnaxagorasMixtureInquiry, state)) return false;
        if (state.IsRedesigned)
        {
            if (!AnaxagorasMixtureInquiryFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsMixtureVial && !await EnsureMixtureVialGrantedAsync()) return false;
            if (state.NeedsMaxHpReward && !await EnsureMaxHpAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureMixtureVialGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<AnaxagorasMixtureVial>().Any())
        {
            foreach (RelicModel old in Owner.Relics.OfType<ParmenidesFixedCup>().ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.OfType<ParmenidesFixedCup>().ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<AnaxagorasMixtureVial>(Owner);
        return Owner.Relics.OfType<AnaxagorasMixtureVial>().Any();
    }

    private async Task<bool> EnsureMaxHpAppliedAsync(RunState run, PhilosophyRunState shared, AnaxagorasMixtureInquiryState state)
    {
        if (state.MaxHpApplied || Owner is null) return true;
        await CreatureCmd.GainMaxHp(Owner.Creature, 6m);
        state.MaxHpApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, AnaxagorasMixtureInquiryState state) =>
        ReferenceEquals(shared.AnaxagorasMixtureInquiry, state) && shared.WesternJourney is { } journey
        && AnaxagorasMixtureInquiryFlow.TryCommitPending(state, journey);

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(AnaxagorasMixtureInquiryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AnaxagorasMixtureInquiryState state)
    {
        string instanceId = state.InstanceId;
        AnaxagorasMixtureInquiryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return AnaxagorasMixtureInquiryFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{AnaxagorasMixtureInquiryFlow.StageKey(stage)}.options.{AnaxagorasMixtureInquiryFlow.ActionKey(action)}",
                action == AnaxagorasMixtureInquiryAction.TakeMixtureVial
                    ? HoverTipFactory.FromRelicExcludingItself<AnaxagorasMixtureVial>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private AnaxagorasMixtureInquiryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AnaxagorasMixtureInquiry is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
        {
            if (state.IsRedesigned)
                return state.IsUsable() ? state : null;
            if (shared.WesternJourney is { } journey
                && AnaxagorasMixtureInquiryFlow.IsJourneyConsistent(state, journey))
                return state;
        }
        return null;
    }

    private void Block(string reason)
    {
        _ready = false;
        _blocked = true;
        if (Owner?.RunState is RunState run && IsActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
            RouteEventMapBoundary.Freeze(run, reason);
        }
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AnaxagorasMixtureInquiryStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{AnaxagorasMixtureInquiryFlow.StageKey(stage)}.description");
}
