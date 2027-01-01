using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed class KantKnowledgeSynthesis : EventModel
{
    private const string LocalizationRoot = "KANT_KNOWLEDGE_SYNTHESIS";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        L10NLookup($"{LocalizationRoot}.pages.INVITATION.description");

    public override IEnumerable<MegaCrit.Sts2.Core.Localization.LocString> GameInfoOptions =>
        new[]
        {
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.INSPECT_HUME"),
            L10NLookup($"{LocalizationRoot}.pages.INVITATION.options.KEEP_HUME"),
        };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => LockedOptions();

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (TryRestoreState() is not { } state || isPreFinished && !state.Closed)
        {
            SetEventState(InitialDescription, LockedOptions());
            Block("KantKnowledgeSynthesis cannot restore its saved event state.");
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
                Block("KantKnowledgeSynthesis run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("KantKnowledgeSynthesis saved event state is unavailable.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("KantKnowledgeSynthesis entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != KantKnowledgeSynthesisAction.None
                && (!await CommitPendingAsync(shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved KantKnowledgeSynthesis choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsGateRule && !await EnsureGateRuleGrantedAsync(state.GrantedRuleVariant))
            {
                Block("KantKnowledgeSynthesis could not verify City Gate Rule replacement on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"KantKnowledgeSynthesis entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(KantKnowledgeSynthesisState expectedState, string expectedInstanceId,
        KantKnowledgeSynthesisStage expectedStage, int expectedActionCount, KantKnowledgeSynthesisAction action)
    {
        if (expectedState.InstanceId != expectedInstanceId || expectedState.Stage != expectedStage
            || expectedState.ConfirmedActions.Count != expectedActionCount) return;
        if (!_ready || _blocked || Interlocked.Exchange(ref _resolving, 1) != 0) return;
        try
        {
            if (Owner?.RunState is not RunState run || !IsActiveRoom(run)) return;
            if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            {
                Block("KantKnowledgeSynthesis run state is unavailable.");
                return;
            }
            if (shared.KantKnowledgeSynthesis is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != KantKnowledgeSynthesisAction.None || state.Closed
                || !KantKnowledgeSynthesisFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"KantKnowledgeSynthesis prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || !await CommitPendingAsync(shared, state))
            {
                Block($"KantKnowledgeSynthesis choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"KantKnowledgeSynthesis committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowConfirmedState(state);
        }
        catch (Exception exception)
        {
            Block($"KantKnowledgeSynthesis choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task<bool> CommitPendingAsync(PhilosophyRunState shared, KantKnowledgeSynthesisState state)
    {
        if (!ReferenceEquals(shared.KantKnowledgeSynthesis, state) || shared.WesternJourney is not { } journey)
            return false;
        bool grantsRule = state.IsRedesigned && state.PendingAction is KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh
            or KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent;
        KantCityGateRuleVariant variant = state.PendingAction == KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent
            ? KantCityGateRuleVariant.Urgent
            : KantCityGateRuleVariant.Weigh;
        if (!KantKnowledgeSynthesisFlow.TryCommitPending(state, journey, WesternRouteGraph.LoadEmbedded()))
            return false;
        if (grantsRule && !await EnsureGateRuleGrantedAsync(variant))
            return false;
        return true;
    }

    private async Task<bool> EnsureGateRuleGrantedAsync(KantCityGateRuleVariant variant)
    {
        if (Owner is null) return false;
        if (Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>()) is KantCityGateRule existing)
        {
            if (existing.ResolveVariant() != variant)
                existing.RuleVariantPayload = KantCityGateRuleState.EncodeVariant(variant);
            return true;
        }
        if (Owner.GetRelicById(ModelDb.GetId<HumeRouteLedger>()) is { } ledger)
            await RelicCmd.Remove(ledger);
        KantCityGateRule rule = (KantCityGateRule)ModelDb.Relic<KantCityGateRule>().ToMutable();
        rule.RuleVariantPayload = KantCityGateRuleState.EncodeVariant(variant);
        await RelicCmd.Obtain(rule, Owner);
        return Owner.GetRelicById(ModelDb.GetId<KantCityGateRule>()) is not null;
    }

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 2);

    private void ShowConfirmedState(KantKnowledgeSynthesisState state)
    {
        _ready = !state.Closed;
        if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(KantKnowledgeSynthesisState state)
    {
        string instanceId = state.InstanceId;
        KantKnowledgeSynthesisStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return KantKnowledgeSynthesisFlow.Options(stage)
            .Select(action => new EventOption(this,
                () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{KantKnowledgeSynthesisFlow.StageKey(stage)}.options.{KantKnowledgeSynthesisFlow.ActionKey(action)}",
                HoverTipsFor(action)))
            .ToArray();
    }

    private static IEnumerable<IHoverTip> HoverTipsFor(KantKnowledgeSynthesisAction action)
    {
        if (action is KantKnowledgeSynthesisAction.ConfirmSynthesisWeigh or KantKnowledgeSynthesisAction.ConfirmBoundaryUrgent)
        {
            try { return HoverTipFactory.FromRelic<KantCityGateRule>(); }
            catch { return Array.Empty<IHoverTip>(); }
        }
        return Array.Empty<IHoverTip>();
    }

    private KantKnowledgeSynthesisState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.KantKnowledgeSynthesis is { } state
            && shared.WesternJourney is { } journey
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:3"
            && KantKnowledgeSynthesisFlow.IsRouteConsistent(state, journey)) return state;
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

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(KantKnowledgeSynthesisState state) =>
        L10NLookup($"{LocalizationRoot}.pages.{KantKnowledgeSynthesisFlow.DescriptionKey(state)}.description");
}
