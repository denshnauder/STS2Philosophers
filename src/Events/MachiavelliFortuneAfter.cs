using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class MachiavelliFortuneAfter : EventModel
{
    private const string LocalizationRoot = "MACHIAVELLI_FORTUNE_AFTER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_PRACTICE"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.LET_FORTUNE_CHANGE"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("MachiavelliFortuneAfter cannot restore its saved event state.");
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
                Block("MachiavelliFortuneAfter run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("MachiavelliFortuneAfter saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("MachiavelliFortuneAfter entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != MachiavelliFortuneAfterAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved MachiavelliFortuneAfter choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsSluiceModel && !await EnsureSluiceModelGrantedAsync())
            {
                Block("MachiavelliFortuneAfter could not verify Sluice Model replacement on resume.");
                return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"MachiavelliFortuneAfter entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(MachiavelliFortuneAfterState expectedState, string expectedInstanceId,
        MachiavelliFortuneAfterStage expectedStage, int expectedActionCount, MachiavelliFortuneAfterAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("MachiavelliFortuneAfter run state is unavailable.");
                return;
            }
            if (shared.MachiavelliFortuneAfter is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != MachiavelliFortuneAfterAction.None || state.Closed
                || !MachiavelliFortuneAfterFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MachiavelliFortuneAfter prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"MachiavelliFortuneAfter choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"MachiavelliFortuneAfter committed choice persistence is unknown: {action}.");
                return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"MachiavelliFortuneAfter choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, MachiavelliFortuneAfterState state)
    {
        bool grantsSluice = state.IsRedesigned && state.PendingAction == MachiavelliFortuneAfterAction.ConfirmSluiceModel;
        if (!CommitPending(shared, state)) return false;
        if (grantsSluice && !await EnsureSluiceModelGrantedAsync()) return false;
        return true;
    }

    private async Task<bool> EnsureSluiceModelGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<MachiavelliSluiceModel>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        MachiavelliSluiceModel model = (MachiavelliSluiceModel)ModelDb.Relic<MachiavelliSluiceModel>().ToMutable();
        await RelicCmd.Obtain(model, Owner);
        return Owner.GetRelicById(ModelDb.GetId<MachiavelliSluiceModel>()) is not null;
    }

    private async Task<bool> EnsureDeckTransformAppliedAsync(RunState run, PhilosophyRunState shared, MachiavelliFortuneAfterState state)
    {
        if (state.TransformApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForTransformation(Owner, prefs);
        foreach (CardModel card in selected)
            await CardCmd.TransformToRandom(card, Owner.RunState.Rng.Niche);
        state.TransformApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static bool CommitPending(PhilosophyRunState shared, MachiavelliFortuneAfterState state) =>
        ReferenceEquals(shared.MachiavelliFortuneAfter, state) && shared.WesternJourney is { } journey
        && MachiavelliFortuneAfterFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(MachiavelliFortuneAfterState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(MachiavelliFortuneAfterState state)
    {
        string instanceId = state.InstanceId;
        MachiavelliFortuneAfterStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return MachiavelliFortuneAfterFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{MachiavelliFortuneAfterFlow.StageKey(stage)}.options.{MachiavelliFortuneAfterFlow.ActionKey(action)}",
                action == MachiavelliFortuneAfterAction.ConfirmSluiceModel
                    ? HoverTipFactory.FromRelic<MachiavelliSluiceModel>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private MachiavelliFortuneAfterState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.MachiavelliFortuneAfter is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && MachiavelliFortuneAfterFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(MachiavelliFortuneAfterState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{MachiavelliFortuneAfterFlow.DescriptionKey(state)}.description");
}
