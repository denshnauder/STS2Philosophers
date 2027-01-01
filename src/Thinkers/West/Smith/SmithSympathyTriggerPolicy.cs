namespace STS2Philosophers;

internal sealed record SmithSympathyTriggerContext(
    bool RunInProgress, bool AtSafeMapBoundary, bool IsSingleplayer, int CurrentActIndex,
    bool SourceIsCompletedNonBossCombat, int CompletedCombatCount, string? CurrentNodeId,
    int LastFixedAct, bool CompletionEdgeEligible, bool HasSavedInstance, bool SavedInstanceUsable,
    bool SavedInstanceClosed, bool SavedRouteConsistent, bool ModelAvailable, int RouteAct = 0,
    bool IsEarlyQuestion = false, bool HasExchangeSeal = true);

internal static class SmithSympathyTriggerPolicy
{
    public static bool ShouldInsert(SmithSympathyTriggerContext context)
    {
        if (!context.RunInProgress || !context.AtSafeMapBoundary || !context.IsSingleplayer
            || !context.ModelAvailable) return false;
        if (context.HasSavedInstance)
            return context.SavedInstanceUsable && !context.SavedInstanceClosed && context.SavedRouteConsistent;
        if (!context.HasExchangeSeal) return false;
        if (context.IsEarlyQuestion)
        {
            return context.CurrentActIndex == 0
                && context.CurrentNodeId == SmithSympathyState.SourceNodeId
                && context.LastFixedAct == 1
                && context.CompletionEdgeEligible;
        }

        int act = context.RouteAct >= 2 ? context.RouteAct - 1 : 0;
        int position = context.RouteAct >= 2 ? context.RouteAct : 1;
        if (context.CurrentActIndex != act) return false;
        return context.SourceIsCompletedNonBossCombat && context.CompletedCombatCount >= 1
            && (context.RouteAct >= 2 || context.CurrentNodeId == SmithSympathyState.SourceNodeId)
            && context.LastFixedAct == position && context.CompletionEdgeEligible;
    }
}
