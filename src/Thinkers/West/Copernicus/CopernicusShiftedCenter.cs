using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

public sealed class CopernicusShiftedCenter : EventModel
{
    private const string LocalizationRoot = "COPERNICUS_SHIFTED_CENTER";
    private int _resolving;
    private bool _ready;
    private bool _blocked;

    public override MegaCrit.Sts2.Core.Localization.LocString InitialDescription =>
        FormatPage(CopernicusShiftedCenterStage.Invitation, null);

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
            Block("CopernicusShiftedCenter cannot restore its saved event state.");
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
                Block("CopernicusShiftedCenter run state is unavailable.");
                return;
            }
            if (TryRestoreState() is not { } state)
            {
                Block("CopernicusShiftedCenter saved event state is unavailable.");
                return;
            }
            if (!state.IsRedesigned && (!CopernicusNativeTravel.TryBindQuestion(run, state)
                || !CopernicusNativeTravel.MatchesSource(run, state.Fork)))
            {
                Block("CopernicusShiftedCenter source fork changed before entry recovery.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block("CopernicusShiftedCenter entry persistence is unknown.");
                return;
            }
            if (state.PendingAction != CopernicusShiftedCenterAction.None
                && ((!state.IsRedesigned && !CopernicusNativeTravel.MatchesSource(run, state.Fork))
                    || !await CommitPendingAsync(run, shared, state)
                    || !await RouteEventMapBoundary.PersistEventAsync(run, shared)))
            {
                Block("The saved CopernicusShiftedCenter choice remains blocked for recovery.");
                return;
            }
            if (state.GrantsAstrolabe && !await EnsureAstrolabeGrantedAsync())
            {
                Block("CopernicusShiftedCenter could not verify Astrolabe grant on resume.");
                return;
            }
            if (state.NeedsCardUpgrade && !await EnsureCardUpgradeAppliedAsync(run, shared, state))
            {
                Block("CopernicusShiftedCenter could not complete card upgrade on resume.");
                return;
            }
            if (IsActiveRoom(run)) ShowOrScheduleTravel(run, state);
        }
        catch (Exception exception)
        {
            Block($"CopernicusShiftedCenter entry failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private async Task Choose(CopernicusShiftedCenterState expectedState, string expectedInstanceId,
        CopernicusShiftedCenterStage expectedStage, int expectedActionCount, CopernicusShiftedCenterAction action)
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
                Block("CopernicusShiftedCenter run state is unavailable.");
                return;
            }
            if (shared.CopernicusShiftedCenter is not { } state || !ReferenceEquals(state, expectedState)
                || state.InstanceId != expectedInstanceId || state.Stage != expectedStage
                || state.ConfirmedActions.Count != expectedActionCount
                || state.PendingAction != CopernicusShiftedCenterAction.None || state.Closed) return;
            if (!state.IsRedesigned && !CopernicusNativeTravel.MatchesSource(run, state.Fork))
            {
                Block("CopernicusShiftedCenter source fork changed before a prepared choice.");
                return;
            }
            if (!CopernicusShiftedCenterFlow.TryPrepare(state, action)) return;
            _ready = false;
            SetEventState(PageDescription(state), LockedOptions());
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"CopernicusShiftedCenter prepared choice persistence is unknown: {action}.");
                return;
            }
            if (!IsActiveRoom(run) || (!state.IsRedesigned && !CopernicusNativeTravel.MatchesSource(run, state.Fork)) || !await CommitPendingAsync(run, shared, state))
            {
                Block($"CopernicusShiftedCenter choice could not commit: {action}.");
                return;
            }
            if (!await RouteEventMapBoundary.PersistEventAsync(run, shared))
            {
                Block($"CopernicusShiftedCenter committed choice persistence is unknown: {action}.");
                return;
            }
            if (IsActiveRoom(run)) ShowOrScheduleTravel(run, state);
        }
        catch (Exception exception)
        {
            Block($"CopernicusShiftedCenter choice failed: {exception}");
        }
        finally
        {
            Volatile.Write(ref _resolving, 0);
        }
    }

    private static bool CommitPending(PhilosophyRunState shared, CopernicusShiftedCenterState state) =>
        ReferenceEquals(shared.CopernicusShiftedCenter, state) && shared.WesternJourney is { } journey
        && shared.DemocritusArrangement is { } democritus && shared.EmpedoclesRootsInquiry is { } empedocles
        && CopernicusShiftedCenterFlow.TryCommitPending(state, journey, democritus, empedocles, WesternRouteGraph.LoadEmbedded());

    private bool IsActiveRoom(RunState run) => RouteEventMapBoundary.IsActiveEvent(run, this, 1);

    private void ShowOrScheduleTravel(RunState run, CopernicusShiftedCenterState state)
    {
        ShowConfirmedState(state);
        if (state.TravelPending) CopernicusNativeTravel.QueueTravel(run, this, state, Block);
    }

    private void ShowConfirmedState(CopernicusShiftedCenterState state)
    {
        _ready = !state.Closed;
        // A finished native event always exposes an unguarded Proceed button.
        // Keep the travel intention locked until native travel exits this room.
        if (state.TravelPending) SetEventState(PageDescription(state), LockedOptions());
        else if (state.Closed) SetEventFinished(PageDescription(state));
        else SetEventState(PageDescription(state), GenerateOptions(state));
    }

    private IReadOnlyList<EventOption> LockedOptions() =>
        [new EventOption(this, null, "ROUTE_EVENT.options.RECOVERING", Array.Empty<IHoverTip>())];

    private IReadOnlyList<EventOption> GenerateOptions(CopernicusShiftedCenterState state)
    {
        string instanceId = state.InstanceId;
        CopernicusShiftedCenterStage stage = state.Stage;
        int actionCount = state.ConfirmedActions.Count;
        return CopernicusShiftedCenterFlow.Options(stage).Select(action =>
        {
            EventOption option = new(this, () => Choose(state, instanceId, stage, actionCount, action),
                $"{LocalizationRoot}.pages.{CopernicusShiftedCenterFlow.StageKey(stage)}.options.{CopernicusShiftedCenterFlow.ActionKey(action)}",
                action == CopernicusShiftedCenterAction.TakeAstrolabe
                    ? HoverTipFactory.FromRelicExcludingItself<CopernicusHeliocentricAstrolabe>().ToArray()
                    : Array.Empty<IHoverTip>());
            ApplyLabels(option.Title, state);
            ApplyLabels(option.Description, state);
            return option;
        }).ToArray();
    }

    private CopernicusShiftedCenterState? TryRestoreState()
    {
        if (Owner?.RunState is RunState run
            && PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared)
            && shared?.CopernicusShiftedCenter is { } state
            && state.InstanceId == $"{LocalizationRoot}:{run.Rng.Seed}:2")
        {
            if (state.IsRedesigned)
                return state.IsUsable() ? state : null;
            if (shared.WesternJourney is { } journey
                && shared.DemocritusArrangement is { } democritus && shared.EmpedoclesRootsInquiry is { } empedocles
                && CopernicusShiftedCenterFlow.IsRouteConsistent(state, journey, democritus, empedocles, WesternRouteGraph.LoadEmbedded()))
                return state;
        }
        return null;
    }

    private async Task<bool> CommitPendingAsync(RunState run, PhilosophyRunState shared, CopernicusShiftedCenterState state)
    {
        if (!ReferenceEquals(shared.CopernicusShiftedCenter, state)) return false;
        if (state.IsRedesigned)
        {
            if (!state.IsUsable() || state.Closed || state.PendingAction == CopernicusShiftedCenterAction.None) return false;
            CopernicusShiftedCenterFlow.Apply(state, state.PendingAction);
            if (!state.IsUsable()) return false;
            if (state.GrantsAstrolabe && !await EnsureAstrolabeGrantedAsync()) return false;
            if (state.NeedsCardUpgrade && !await EnsureCardUpgradeAppliedAsync(run, shared, state)) return false;
            return true;
        }
        return CommitPending(shared, state);
    }

    private async Task<bool> EnsureAstrolabeGrantedAsync()
    {
        if (Owner is null) return false;
        if (Owner.Relics.OfType<CopernicusHeliocentricAstrolabe>().Any())
        {
            foreach (RelicModel old in Owner.Relics.Where(r => r is BaconCounterexampleBox or SocratesQuestionCup).ToArray())
                await RelicCmd.Remove(old);
            return true;
        }
        foreach (RelicModel old in Owner.Relics.Where(r => r is BaconCounterexampleBox or SocratesQuestionCup).ToArray())
            await RelicCmd.Remove(old);
        await RelicCmd.Obtain<CopernicusHeliocentricAstrolabe>(Owner);
        return Owner.Relics.OfType<CopernicusHeliocentricAstrolabe>().Any();
    }

    private async Task<bool> EnsureCardUpgradeAppliedAsync(RunState run, PhilosophyRunState shared, CopernicusShiftedCenterState state)
    {
        if (state.UpgradeApplied || Owner is null) return true;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
        IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
        foreach (CardModel card in selected)
            CardCmd.Upgrade(card);
        state.UpgradeApplied = true;
        return await RouteEventMapBoundary.PersistEventAsync(run, shared);
    }

    private void Block(string reason)
    {
        _ready = false;
        _blocked = true;
        if (Owner?.RunState is RunState run && IsActiveRoom(run))
        {
            if (!IsFinished) SetEventState(Description ?? InitialDescription, LockedOptions());
        }
        if (Owner?.RunState is RunState current) RouteEventMapBoundary.Freeze(current, reason);
        else Log.Error($"[STS2Philosophers] {reason}");
    }

    private MegaCrit.Sts2.Core.Localization.LocString PageDescription(CopernicusShiftedCenterState state) => FormatPage(state.Stage, state);

    private MegaCrit.Sts2.Core.Localization.LocString FormatPage(CopernicusShiftedCenterStage stage, CopernicusShiftedCenterState? state)
    {
        var description = L10NLookup($"{LocalizationRoot}.pages.{CopernicusShiftedCenterFlow.StageKey(stage)}.description");
        ApplyLabels(description, state);
        return description;
    }
    private void ApplyLabels(MegaCrit.Sts2.Core.Localization.LocString text, CopernicusShiftedCenterState? state)
    {
        string Label(string key) => L10NLookup($"{LocalizationRoot}.{key}").GetFormattedText();
        string Exit(int index)
        {
            string name = Label(index == 0 ? "labels.EXIT_A" : "labels.EXIT_B");
            if (state?.Fork?.Exits is not { Count: 2 }) return name;
            string type = state.Fork.Exits[index].PointType switch
            {
                "RestSite" => "REST_SITE", "Unknown" => "UNKNOWN", "Shop" => "SHOP", "Treasure" => "TREASURE",
                "Monster" => "MONSTER", "Elite" => "ELITE", "Boss" => "BOSS", "Ancient" => "ANCIENT", _ => "UNASSIGNED",
            };
            return $"{name} ({Label($"map_points.{type}")})";
        }
        text.Add("ExitA", Exit(0)); text.Add("ExitB", Exit(1));
        text.Add("Order", state?.Order is { Count: > 0 } order
            ? string.Join(" → ", order.Select(o => Label($"observations.{o.ToString().ToUpperInvariant()}")))
            : Label("observations.EMPTY"));
    }
}
