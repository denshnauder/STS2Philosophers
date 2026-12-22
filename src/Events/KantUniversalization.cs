using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class KantUniversalization : EventModel
{
    private const string LocalizationRoot = "KANT_UNIVERSALIZATION";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.ACT2_GATE_A.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.ACT2_GATE_A.options.CHOOSE_WEIGH_BRANCH"),
            L10NLookup($"{LocalizationRoot}.pages.ACT2_GATE_A.options.CHOOSE_URGENT_BRANCH"),
            L10NLookup($"{LocalizationRoot}.pages.ACT2_GATE_A.options.CHOOSE_DECLINE_BRANCH"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("KantUniversalization cannot restore its saved event state.");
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
                Block("KantUniversalization run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("KantUniversalization saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("KantUniversalization entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != KantUniversalizationAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved KantUniversalization choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsGateRule && !await EnsureGateRuleGrantedAsync(state.GrantedRuleVariant))
            {
                Block("KantUniversalization could not verify City Gate Rule replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"KantUniversalization entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(KantUniversalizationState expectedState, string expectedInstanceId,
        KantUniversalizationStage expectedStage, int expectedActionCount, KantUniversalizationAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("KantUniversalization run state is unavailable.");
                return;
            }
            if (shared.KantUniversalization is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != KantUniversalizationAction.None || state.Closed
                || !KantUniversalizationFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"KantUniversalization prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"KantUniversalization choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"KantUniversalization committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"KantUniversalization choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, KantUniversalizationState state)
    {
        if (!CommitPending(shared, state)) return false;
        if (state.GrantsGateRule && !await EnsureGateRuleGrantedAsync(state.GrantedRuleVariant)) return false;
        return true;
    }

    private async Task<bool> EnsureGateRuleGrantedAsync(KantCityGateRuleVariant variant)
    {
        if (Owner is null) return false;
        string encoded = KantCityGateRuleState.EncodeVariant(variant);
        RelicModel? routeRelic = Owner.Relics.FirstOrDefault(r =>
            r is MontesquieuThreeCabinetCharter or VoltaireBannedPamphlet or LutherCrossedSignature);
        if (Owner.Relics.OfType<KantCityGateRule>().FirstOrDefault() is { } existing)
        {
            existing.RuleVariantPayload = encoded;
            if (routeRelic is not null)
                await RelicCmd.Remove(routeRelic);
            return true;
        }
        if (routeRelic is not null)
            await RelicCmd.Remove(routeRelic);
        await RelicCmd.Obtain<KantCityGateRule>(Owner);
        if (Owner.Relics.OfType<KantCityGateRule>().FirstOrDefault() is { } obtained)
        {
            obtained.RuleVariantPayload = encoded;
            return true;
        }
        return false;
    }

    private static bool CommitPending(PhilosophyRunState shared, KantUniversalizationState state) =>
        ReferenceEquals(shared.KantUniversalization, state) && shared.WesternJourney is { } journey
        && KantUniversalizationFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run)
    {
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            || shared?.KantUniversalization is not { } state) return false;
        return RouteEventMapBoundary.IsActiveEvent(run, this, state.ActIndex - 1);
    }

    private void ShowConfirmedState(KantUniversalizationState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(KantUniversalizationState state)
    {
        string instanceId = state.InstanceId;
        KantUniversalizationStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        string pageKey = state.IsRedesigned
            ? KantUniversalizationFlow.DescriptionKey(state)
            : KantUniversalizationFlow.StageKey(stage);
        return KantUniversalizationFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{pageKey}.options.{OptionKey(state, action)}",
                OptionHoverTips(action)))
            .ToArray();
    }

    private static IReadOnlyList<IHoverTip> OptionHoverTips(KantUniversalizationAction action)
    {
        if (action is KantUniversalizationAction.ConfirmWeighRule or KantUniversalizationAction.ConfirmUrgentRule)
            return HoverTipFactory.FromRelicExcludingItself<KantCityGateRule>().ToArray();
        return Array.Empty<IHoverTip>();
    }

    private KantUniversalizationState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.KantUniversalization is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:{state.ActIndex}"
            && KantUniversalizationFlow.IsRouteConsistent(state, journey)) return state;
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

    private static string KeepKey(KantUniversalizationState? state) =>
        state is { ActIndex: 2 } ? "KEEP_ROUSSEAU_EARLY" : "KEEP_ROUSSEAU";

    private static string OptionKey(KantUniversalizationState state, KantUniversalizationAction action) =>
        action == KantUniversalizationAction.KeepRousseau
            ? KeepKey(state)
            : KantUniversalizationFlow.ActionKey(action);

    private static string PageKey(KantUniversalizationState state)
    {
        string key = KantUniversalizationFlow.DescriptionKey(state);
        return !state.IsRedesigned && state.ActIndex == 2 && key is "INVITATION" or "RESULT_KEPT" ? key + "_EARLY" : key;
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(KantUniversalizationState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{PageKey(state)}.description");
}
