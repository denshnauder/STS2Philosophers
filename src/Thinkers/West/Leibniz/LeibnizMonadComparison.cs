using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class LeibnizMonadComparison : EventModel
{
    private const string LocalizationRoot = "LEIBNIZ_MONAD_COMPARISON";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.COMPARE_RECORDS"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_SPINOZA"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("LeibnizMonadComparison cannot restore its saved event state.");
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
                Block("LeibnizMonadComparison run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("LeibnizMonadComparison saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("LeibnizMonadComparison entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != LeibnizMonadComparisonAction.None
                && (!await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved LeibnizMonadComparison choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsTwinPocketWatch && !await EnsureTwinPocketWatchGrantedAsync())
            {
                Block("LeibnizMonadComparison could not verify Twin Pocket Watch grant on resume.");
                return;
            }
            if (state.NeedsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state))
            {
                Block("LeibnizMonadComparison could not complete deck transform on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"LeibnizMonadComparison entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(LeibnizMonadComparisonState expectedState, string expectedInstanceId,
        LeibnizMonadComparisonStage expectedStage, int expectedActionCount, LeibnizMonadComparisonAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("LeibnizMonadComparison run state is unavailable.");
                return;
            }
            if (shared.LeibnizMonadComparison is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != LeibnizMonadComparisonAction.None || state.Closed
                || !LeibnizMonadComparisonFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LeibnizMonadComparison prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"LeibnizMonadComparison choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"LeibnizMonadComparison committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"LeibnizMonadComparison choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, LeibnizMonadComparisonState state)
    {
        if (!ReferenceEquals(shared.LeibnizMonadComparison, state)) return false;
        if (state.IsRedesigned)
        {
            if (!LeibnizMonadComparisonFlow.TryCommitPendingRedesigned(state)) return false;
            if (state.GrantsTwinPocketWatch && !await EnsureTwinPocketWatchGrantedAsync()) return false;
            if (state.NeedsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureTwinPocketWatchGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<LeibnizTwinPocketWatch>().Any())
        {
            foreach (RelicModel old in Owner.Relics.OfType<SpinozaGrindingFrame>().ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.OfType<SpinozaGrindingFrame>().ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<LeibnizTwinPocketWatch>(Owner);
        return Owner.Relics.OfType<LeibnizTwinPocketWatch>().Any();
    }

    private async Task<bool> EnsureDeckTransformAppliedAsync(RunState run, PhilosophyRunState shared, LeibnizMonadComparisonState state)
    {
        if (state.TransformApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForTransformation(Owner, prefs);
        foreach (CardModel card in selected)
            await CardCmd.TransformToRandom(card, Owner.RunState.Rng.Niche);
        state.TransformApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, LeibnizMonadComparisonState state) =>
        ReferenceEquals(shared.LeibnizMonadComparison, state) && shared.WesternJourney is { } journey
        && LeibnizMonadComparisonFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowConfirmedState(LeibnizMonadComparisonState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(LeibnizMonadComparisonState state)
    {
        string instanceId = state.InstanceId;
        LeibnizMonadComparisonStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return LeibnizMonadComparisonFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{LeibnizMonadComparisonFlow.StageKey(stage)}.options.{LeibnizMonadComparisonFlow.ActionKey(action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(LeibnizMonadComparisonAction action) =>
        action == LeibnizMonadComparisonAction.TakeTwinPocketWatch
            ? HoverTipFactory.FromRelicExcludingItself<LeibnizTwinPocketWatch>().ToArray()
            : Array.Empty<IHoverTip>();

    private LeibnizMonadComparisonState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.LeibnizMonadComparison is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
        {
            if (state.IsRedesigned)
                return state.IsUsable() ? state : null;
            if (shared.WesternJourney is { } journey
                && LeibnizMonadComparisonFlow.IsRouteConsistent(state, journey))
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(LeibnizMonadComparisonState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{LeibnizMonadComparisonFlow.DescriptionKey(state)}.description");
}
