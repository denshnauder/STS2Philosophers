namespace STS2Philosophers;

internal sealed record MontesquieuBalanceTriggerContext(
    bool RunInProgress, bool AtSafeMapBoundary, bool IsSingleplayer, int CurrentActIndex,
    bool SourceIsCompletedNonBossCombat, int CompletedCombatCount, string? CurrentNodeId,
    int LastFixedAct, bool CompletionEdgeEligible, bool HasSavedInstance, bool SavedInstanceUsable,
    bool SavedInstanceClosed, bool SavedRouteConsistent, bool ModelAvailable, int RouteAct = 0,
    bool IsEarlyQuestion = false, bool HasDivisionSeal = true);

internal static class MontesquieuBalanceTriggerPolicy
{
    public static bool ShouldInsert(MontesquieuBalanceTriggerContext context)
    {
        if (!context.RunInProgress || !context.AtSafeMapBoundary || !context.IsSingleplayer
            || !context.ModelAvailable) return false;
        if (context.HasSavedInstance)
            return context.SavedInstanceUsable && !context.SavedInstanceClosed && context.SavedRouteConsistent;
        if (!context.HasDivisionSeal) return false;
        if (context.IsEarlyQuestion)
        {
            return context.CurrentActIndex == 0
                && context.CurrentNodeId == MontesquieuBalanceState.SourceNodeId
                && context.LastFixedAct == 1
                && context.CompletionEdgeEligible;
        }

        // Act 2 fixed (after Ancient) or legacy route-act placement.
        int act = context.RouteAct >= 2 ? context.RouteAct - 1 : 0;
        int position = context.RouteAct >= 2 ? context.RouteAct : 1;
        if (context.CurrentActIndex != act) return false;
        return context.SourceIsCompletedNonBossCombat && context.CompletedCombatCount >= 1
            && (context.RouteAct >= 2 || context.CurrentNodeId == MontesquieuBalanceState.SourceNodeId)
            && context.LastFixedAct == position && context.CompletionEdgeEligible;
    }
}
