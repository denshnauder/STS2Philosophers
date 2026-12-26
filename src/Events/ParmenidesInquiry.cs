using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class ParmenidesInquiry : EventModel
{
    private const string LocalizationRoot = "PARMENIDES_INQUIRY";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        PageDescription(ParmenidesInquiryStage.Invitation);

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
            Block("ParmenidesInquiry cannot restore its saved event state.");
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
                Block("ParmenidesInquiry run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("ParmenidesInquiry saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("ParmenidesInquiry entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != ParmenidesInquiryAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved ParmenidesInquiry choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsFixedCup && !await EnsureFixedCupGrantedAsync())
            {
                Block("ParmenidesInquiry could not verify Fixed Cup grant on resume.");
                return;
            }
            if (state.NeedsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state))
            {
                Block("ParmenidesInquiry could not complete deck transform on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"ParmenidesInquiry entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(ParmenidesInquiryState expectedState, string expectedInstanceId,
        ParmenidesInquiryStage expectedStage, int expectedActionCount, ParmenidesInquiryAction action)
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
                Block("ParmenidesInquiry run state is unavailable.");
                return;
            }
            if (shared.ParmenidesInquiry is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != ParmenidesInquiryAction.None || state.Closed
                || !ParmenidesInquiryFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state.Stage), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"ParmenidesInquiry prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"ParmenidesInquiry choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"ParmenidesInquiry committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"ParmenidesInquiry choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, ParmenidesInquiryState state)
    {
        if (!ReferenceEquals(shared.ParmenidesInquiry, state)) return false;
        if (state.IsRedesigned)
        {
            if (!ParmenidesInquiryFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsFixedCup && !await EnsureFixedCupGrantedAsync()) return false;
            if (state.NeedsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureFixedCupGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<ParmenidesFixedCup>().Any())
        {
            foreach (RelicModel old in Owner.Relics.OfType<HeraclitusLyre>().ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.OfType<HeraclitusLyre>().ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<ParmenidesFixedCup>(Owner);
        return Owner.Relics.OfType<ParmenidesFixedCup>().Any();
    }

    private async Task<bool> EnsureDeckTransformAppliedAsync(RunState run, PhilosophyRunState shared, ParmenidesInquiryState state)
    {
        if (state.TransformApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForTransformation(Owner, prefs);
        foreach (CardModel card in selected)
            await CardCmd.TransformToRandom(card, Owner.RunState.Rng.Niche);
        state.TransformApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, ParmenidesInquiryState state) =>
        ReferenceEquals(shared.ParmenidesInquiry, state) && shared.WesternJourney is { } journey
        && ParmenidesInquiryFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 0);

    private void ShowConfirmedState(ParmenidesInquiryState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state.Stage));
        else SetEventState(PageDescription(state.Stage), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(ParmenidesInquiryState state)
    {
        string instanceId = state.InstanceId;
        ParmenidesInquiryStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return ParmenidesInquiryFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{ParmenidesInquiryFlow.StageKey(stage)}.options.{ParmenidesInquiryFlow.ActionKey(action)}",
                action == ParmenidesInquiryAction.TakeFixedCup
                    ? HoverTipFactory.FromRelicExcludingItself<ParmenidesFixedCup>().ToArray()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private ParmenidesInquiryState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.ParmenidesInquiry is { } state && state.IsUsable()) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(ParmenidesInquiryStage stage) =>
        L10NLookup($"{LocalizationRoot}.pages.{ParmenidesInquiryFlow.StageKey(stage)}.description");
}
