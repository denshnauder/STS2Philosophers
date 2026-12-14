using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

/// <summary>
/// Presents the act's fixed philosophy room at the boundary right after the
/// act's ancient event. The room's own selector decides whether it applies, so
/// an absent or ineligible room simply leaves the original proceed untouched.
/// </summary>
internal static class ActFixedEntryHost
{
    internal static bool TryPrepare(RunState run, out EventRoom? room)
    {
        room = null;
        if (run.CurrentActIndex is not (1 or 2)) return false;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null)
            return false;
        if (shared.WesternJourney is not { } journey)
        {
            // Eastern fixed act boundaries have no WesternJourney:
            // act two offers the PhilosophersGaze successor, and act three offers
            // Han Fei when the player holds Ink Line from Xunzi's branch.
            EventModel? eastern;
            try
            {
                using (FixedEntryScope.Begin())
                {
                    eastern = run.CurrentActIndex switch
                    {
                        1 => ActTwoPhilosophersGazePatch.TrySelectFixedNative(run),
                        2 => HanFeiPublicStandardPatch.TrySelectFixedNative(run),
                        _ => null,
                    };
                }
            }
            catch (Exception exception)
            {
                Log.Error($"[STS2Philosophers] The Eastern act boundary failed: {exception}");
                return false;
            }
            if (eastern is null) return false;
            if (eastern is PhilosophersGaze)
            {
                shared.PhilosophersGazeFixedEntryAct = run.CurrentActIndex + 1;
            }
            room = new EventRoom(eastern);
            return true;
        }
        // Released 0.5.25 records predate route-name fields, but their exact
        // fixed Schopenhauer record witnesses the Socratic will/value line.
        // Recover that identity before the third-act selector asks its route.
        if (!journey.RouteRules && journey.EntryNodeId.Length == 0
            && shared.SchopenhauerWillDenial is { FixedMode: true, ActIndex: 2 } released
            && released.InstanceId == $"SCHOPENHAUER_WILL_DENIAL:{run.Rng.Seed}:2"
            && released.IsUsable()
            && run.Players.Count == 1
            && run.Players[0].Relics.OfType<SocratesBalanceWeight>().Any(relic => relic.CanOfferNativeQuestion)
            && ((!released.Closed && journey.CurrentNodeId == SchopenhauerWillDenialState.FixedSourceNodeId)
                || (released.Closed && journey.CompletedEdgeIds.Contains(SchopenhauerWillDenialState.FixedCompletionEdgeId)
                    && journey.CurrentNodeId == "ARTHUR_SCHOPENHAUER__VIRTUE_AND_HAPPINESS__CORE")))
        {
            journey.EntryNodeId = SchopenhauerWillDenialState.FixedSourceNodeId;
            journey.RouteId = "WILL_AND_VALUE";
            journey.RouteRules = true;
        }
        // The position is open when the previous act's fixed event was taken
        // (act index + 1) or when it was not (act index). Both are real runs.
        int act = run.CurrentActIndex;
        if (journey.LastFixedAct > act + 1) return false;
        // A run that declined the previous act's fixed event arrives with that
        // slot still open. One that declined twice arrives behind it, and the
        // skipped slots are exactly what declining means; the boundary fills this
        // act's slot anyway instead of leaving the act without its fixed event.
        if (journey.LastFixedAct < act) journey.LastFixedAct = act;
        // The boundary fills this act's slot: the rooms and their own consistency
        // rules read the slot being filled, not the last one filled.
        int arrived = journey.LastFixedAct;
        if (arrived == act) journey.LastFixedAct = act + 1;
        // The boundary is where the run learns which act it is in. Rooms and
        // questions record their result against this act, not against the act
        // written on an edge.
        journey.Act = act + 1;
        // A run that never took the first act's question still has to follow a
        // line: the design gives every entry a default one, and it is the first
        // line the route table lists for that entry.
        WesternRouteGraph.NameDefaultRoute(journey);
        // The boundary runs inside the game's proceed flow: a room that throws must
        // cost the run its fixed event, not its transition into the act.
        EventModel? model;
        try
        {
            using (FixedEntryScope.Begin()) model = NativeQuestionNodeEvents.TrySelectAtActBoundary(run);
        }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] The act boundary failed: {exception}");
            journey.LastFixedAct = arrived;
            return false;
        }
        if (model is null)
        {
            journey.LastFixedAct = arrived;
            return false;
        }
        if (model is PhilosophersGaze)
        {
            // The Eastern slot is shared by both fixed-entry paths.
            shared.PhilosophersGazeFixedEntryAct = run.CurrentActIndex + 1;
        }
        room = new EventRoom(model);
        return true;
    }
}
