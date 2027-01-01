using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class BeauvoirOther : EventModel
{
    private const string LocalizationRoot = "BEAUVOIR_OTHER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.HEAR_TESTIMONY"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_WOLLSTONECRAFT"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("BeauvoirOther cannot restore its saved event state.");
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
                Block("BeauvoirOther run state is unavailable."); return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("BeauvoirOther saved event state is unavailable."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("BeauvoirOther entry persistence is unknown."); return;
            }
            if (state.PendingAction != BeauvoirOtherAction.None
                && (!await CommitPendingAsync(shared, state) || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved BeauvoirOther choice remains blocked for recovery."); return;
            }
            if (state.GrantsTwoSignatures && !await EnsureTwoSignaturesGrantedAsync())
            {
                Block("BeauvoirOther could not verify Two Signatures replacement on resume."); return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"BeauvoirOther entry failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task Choose(BeauvoirOtherState expectedState, string expectedInstanceId,
        BeauvoirOtherStage expectedStage, int expectedActionCount, BeauvoirOtherAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("BeauvoirOther run state is unavailable."); return;
            }
            if (shared.BeauvoirOther is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != BeauvoirOtherAction.None || state.Closed
                || !BeauvoirOtherFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"BeauvoirOther prepared choice persistence is unknown: {action}."); return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"BeauvoirOther choice could not commit: {action}."); return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"BeauvoirOther committed choice persistence is unknown: {action}."); return;
            }
            if (state.GrantsDeckTransform && !await EnsureDeckTransformAppliedAsync(run, shared, state)) return;
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception) { Block($"BeauvoirOther choice failed: {exception}"); }
        finally { Volatile.Write(ref _resolving, 0); }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, BeauvoirOtherState state)
    {
        if (!ReferenceEquals(shared.BeauvoirOther, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsSignatures = state.IsRedesigned && state.PendingAction is
            BeauvoirOtherAction.ConfirmRecordSubjectSituation
            or BeauvoirOtherAction.ConfirmShiftToNormRepetition;
        if (!BeauvoirOtherFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsSignatures && !await EnsureTwoSignaturesGrantedAsync())
            return false;
        return true;
    }

    private async Task<bool> EnsureTwoSignaturesGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<BeauvoirTwoSignatures>()) is not null)
            return true;
        RelicModel? toRemove = Owner.GetRelicById(ModelDb.GetId<WollstonecraftCoSeatPass>())
            ?? Owner.GetRelicById(ModelDb.GetId<RousseauUncarvedStone>())
            ?? Owner.GetRelicById(ModelDb.GetId<MerleauPontyBlindCane>())
            ?? Owner.GetRelicById(ModelDb.GetId<DescartesThinkingLens>())
            ?? Owner.GetRelicById(ModelDb.GetId<SartreUnsignedPass>())
            ?? Owner.GetRelicById(ModelDb.GetId<KierkegaardBridgeVoucher>());
        if (toRemove is not null)
            await RelicCmd.Remove(toRemove);
        BeauvoirTwoSignatures signatures = (BeauvoirTwoSignatures)ModelDb.Relic<BeauvoirTwoSignatures>().ToMutable();
        await RelicCmd.Obtain(signatures, Owner);
        return Owner.GetRelicById(ModelDb.GetId<BeauvoirTwoSignatures>()) is not null;
    }

    private async Task<bool> EnsureDeckTransformAppliedAsync(RunState run, PhilosophyRunState shared, BeauvoirOtherState state)
    {
        if (state.TransformApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForTransformation(Owner, prefs);
        foreach (CardModel card in selected)
        {
            await CardCmd.TransformToRandom(card, Owner.RunState.Rng.Niche);
        }
        state.TransformApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private static int ActiveActIndex(RunState run) =>
        PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) && shared?.BeauvoirOther is { } state
            ? Math.Clamp(state.ActIndex, 2, 3) - 1 : 2;

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, ActiveActIndex(run));

    private void ShowConfirmedState(BeauvoirOtherState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(BeauvoirOtherState state)
    {
        string instanceId = state.InstanceId;
        BeauvoirOtherStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string variant = state.IsRedesigned ? string.Empty : SourceVariant();
        return BeauvoirOtherFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{BeauvoirOtherFlow.StageKey(stage)}.options.{OptionKey(action, variant)}",
                action is BeauvoirOtherAction.ConfirmRecordSubjectSituation
                    or BeauvoirOtherAction.ConfirmShiftToNormRepetition
                    ? HoverTipFactory.FromRelic<BeauvoirTwoSignatures>()
                    : Array.Empty<IHoverTip>()))
            .ToArray();
    }

    private string SourceVariant()
    {
        if (Owner?.RunState is not RunState run
            || !PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared is null) return string.Empty;
        return shared.WesternJourney?.CurrentNodeId switch
        {
            BeauvoirOtherState.SartreSourceNodeId => "_SARTRE",
            BeauvoirOtherState.MerleauSourceNodeId => "_MERLEAU",
            _ => string.Empty,
        };
    }

    private static string OptionKey(BeauvoirOtherAction action, string variant) =>
        action == BeauvoirOtherAction.KeepWollstonecraft
            ? variant switch
            {
                "_SARTRE" => "KEEP_SARTRE",
                "_MERLEAU" => "KEEP_MERLEAU",
                _ => "KEEP_WOLLSTONECRAFT",
            }
            : BeauvoirOtherFlow.ActionKey(action);

    private BeauvoirOtherState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.BeauvoirOther is { } state && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && BeauvoirOtherFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(BeauvoirOtherState state)
    {
        string key = BeauvoirOtherFlow.DescriptionKey(state);
        if (state.IsRedesigned && state.Stage == BeauvoirOtherStage.RedesignedA && state.FromWollstonecraftOrSartre)
        {
            key = "REDESIGNED_A_ALT";
        }
        else if (!state.IsRedesigned)
        {
            string variant = SourceVariant();
            if (variant.Length > 0 && key is "INVITATION" or "RESULT_KEPT")
                key += variant;
        }
        return L10NLookup($"{LocalizationRoot}.pages.{key}.description");
    }
}
