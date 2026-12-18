using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class AristotleCivicInquiry : EventModel
{
    private const string LocalizationRoot = "ARISTOTLE_CIVIC_INQUIRY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(AristotleCivicInquiryStage.Invitation);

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
            Block("AristotleCivicInquiry cannot restore its saved event state.");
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
                Block("AristotleCivicInquiry run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("AristotleCivicInquiry saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("AristotleCivicInquiry entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != AristotleCivicInquiryAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved AristotleCivicInquiry choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsSoleSealLedger && !await EnsureRotationLedgerGrantedAsync(AristotleLedgerVariant.SoleSeal))
            {
                Block("AristotleCivicInquiry could not verify Sole Seal Ledger replacement.");
                return;
            }
            if (state.GrantsRotationLedger && !await EnsureRotationLedgerGrantedAsync(AristotleLedgerVariant.Rotation))
            {
                Block("AristotleCivicInquiry could not verify Rotation Ledger replacement.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AristotleCivicInquiry entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(AristotleCivicInquiryState expectedState, string expectedInstanceId,
        AristotleCivicInquiryStage expectedStage, int expectedActionCount, AristotleCivicInquiryAction action)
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
                Block("AristotleCivicInquiry run state is unavailable.");
                return;
            }
            if (shared.AristotleCivicInquiry is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != AristotleCivicInquiryAction.None || state.Closed
                || !AristotleCivicInquiryFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AristotleCivicInquiry prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"AristotleCivicInquiry choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"AristotleCivicInquiry committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"AristotleCivicInquiry choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, AristotleCivicInquiryState state)
    {
        if (!ReferenceEquals(shared.AristotleCivicInquiry, state) || shared.WesternJourney is not { } journey)
            return false;
        AristotleLedgerVariant? variant = state.PendingAction switch
        {
            AristotleCivicInquiryAction.ConfirmSoleSeal => AristotleLedgerVariant.SoleSeal,
            AristotleCivicInquiryAction.ConfirmRotation => AristotleLedgerVariant.Rotation,
            _ => null,
        };
        if (!AristotleCivicInquiryFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        return variant is null || await EnsureRotationLedgerGrantedAsync(variant.Value);
    }

    private async Task<bool> EnsureRotationLedgerGrantedAsync(AristotleLedgerVariant variant)
    {
        if (Owner is null) return false;
        AristotleRotationLedger? existing = Owner.Relics.OfType<AristotleRotationLedger>().FirstOrDefault();
        if (existing is not null)
        {
            existing.ConfigureVariant(variant);
            return true;
        }
        PlatoCivicSeal? seal = Owner.Relics.OfType<PlatoCivicSeal>().FirstOrDefault();
        if (seal is not null)
            await RelicCmd.Remove(seal);
        await RelicCmd.Obtain<AristotleRotationLedger>(Owner);
        AristotleRotationLedger? granted = Owner.Relics.OfType<AristotleRotationLedger>().FirstOrDefault();
        granted?.ConfigureVariant(variant);
        return granted is not null;
    }

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(AristotleCivicInquiryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(AristotleCivicInquiryState state)
    {
        string instanceId = state.InstanceId;
        AristotleCivicInquiryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string stageKey = AristotleCivicInquiryFlow.StageKey(state);
        return AristotleCivicInquiryFlow.Options(state)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{stageKey}.options.{AristotleCivicInquiryFlow.ActionKey(action)}",
                Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private AristotleCivicInquiryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.AristotleCivicInquiry is { } state && state.IsUsable()) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AristotleCivicInquiryStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{AristotleCivicInquiryFlow.StageKey(stage)}.description");

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(AristotleCivicInquiryState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{AristotleCivicInquiryFlow.DescriptionKey(state)}.description");
}

