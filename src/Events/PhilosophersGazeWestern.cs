using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

public sealed partial class PhilosophersGaze
{
    private static readonly HashSet<string> ReviewedOpeningRoutes =
    [
        "STRUCTURE_AND_EXCLUSION",
        "APPEARANCE_AND_INTERPRETATION",
        "EMBODIED_PERCEPTION",
        "UNCONSCIOUS_AND_NORM",
        "SOCIAL_CRITIQUE",
        "FORTUNE_AND_VIRTUE",
        "EXPERIENCE_AND_SELF",
        "NATURE_AND_BECOMING",
        "WILL_AND_VALUE",
        "INDIVIDUAL_COMMITMENT",
        "FORMAL_LANGUAGE",
        "EDUCATION_AND_SITUATION",
        "CHECKS_AND_JUSTICE",
        "CONSEQUENCE_AND_FREEDOM",
        "SYMPATHY_AND_PUBLIC_ACTION",
        "GENEALOGY_AND_POWER",
    ];

    private EventOption WesternOption(Func<Task> action, string key, IEnumerable<IHoverTip>? tips = null) =>
        new(this, action, $"{LocalizationPrefix}.WESTERN.options.{key}", tips ?? Array.Empty<IHoverTip>());

    private Task ReturnToUnifiedInvitations()
    {
        if (IsActOne()) SetEventState(PageDescription(PhilosophersGazePage.Initial), GenerateActOneInitialOptions());
        return Task.CompletedTask;
    }

    private Task ShowWesternThinker(string thinkerId)
    {
        if (!IsActOne()
            || !PhilosophersGazeActOneCandidatePolicy.Contains(GetActOneCandidates(), thinkerId)
            || !WesternRouteCatalog.EntryThinkerIds.Contains(thinkerId, StringComparer.Ordinal))
        {
            return Task.CompletedTask;
        }

        if (thinkerId == "PLATO")
        {
            return ShowEastPage(PhilosophersGazePage.PLATO_A);
        }

        if (thinkerId == "DESCARTES")
        {
            return ShowEastPage(PhilosophersGazePage.DESCARTES_A);
        }

        if (thinkerId == "ARISTOTLE")
        {
            return ShowEastPage(PhilosophersGazePage.ARISTOTLE_A);
        }

        if (thinkerId == "ROUSSEAU")
        {
            return ShowEastPage(PhilosophersGazePage.ROUSSEAU_A);
        }

        if (thinkerId == "HERACLITUS")
        {
            return ShowEastPage(PhilosophersGazePage.HERACLITUS_A);
        }

        if (thinkerId == "SOCRATES")
        {
            return ShowEastPage(PhilosophersGazePage.SOCRATES_A);
        }

        List<EventOption> options = [];
        foreach (WesternProblem problem in WesternRouteCatalog.Problems.Where(p => p.EntryThinkerId == thinkerId))
        {
            RelicModel relic = WesternEntryRelic(problem.ProblemId);
            string entryNode = $"{thinkerId}__{problem.ProblemId}__CORE";
            WesternRouteDefinition[] routes = WesternRouteTable.Instance.Routes
                .Where(route => route.EntryNodeId == entryNode && ReviewedOpeningRoutes.Contains(route.RouteId))
                .ToArray();
            if (routes.Length <= 1)
            {
                options.Add(WesternOption(() => ObtainWesternEntry(thinkerId, problem.ProblemId,
                    routes.FirstOrDefault()?.RouteId), problem.ProblemId, relic.HoverTips));
                continue;
            }
            // Several lines share this entry. The player chooses the default
            // mainline here, before the first act, so a run that never sees an
            // extra question still has a playable line; this spends no fixed
            // event and no question point.
            foreach (WesternRouteDefinition route in routes)
            {
                options.Add(WesternOption(() => ObtainWesternEntry(thinkerId, problem.ProblemId, route.RouteId),
                    $"{problem.ProblemId}.{route.RouteId}", relic.HoverTips));
            }
        }
        options.Add(WesternOption(ReturnToUnifiedInvitations, "BACK_UNIFIED"));
        options.Add(WesternOption(ConfirmActOneDecline, "DECLINE"));
        SetEventState(L10NLookup($"{LocalizationPrefix}.WESTERN_{thinkerId}.description"), options);
        return Task.CompletedTask;
    }

    private async Task ObtainWesternEntry(string thinkerId, string problemId, string? routeId = null,
        PhilosophersGazePage? resultPage = null)
    {
        if (!IsActiveEventRoom() || !TryBeginResolution()) return;
        try
        {
            if (Owner is not { } owner || owner.RunState is not RunState run) return;
            if (!PhilosophyRunStateService.TryGet(run, out var state) || state is null) return;
            GeneratedCandidates candidates = GetActOneCandidates();
            if (!WesternEntryPolicy.CanChoose(state, candidates, thinkerId, problemId, run.CurrentActIndex,
                IsFinished, !PhilosophersGazeRelicGrantPolicy.CanGrant(GetOwnership(owner)))) return;
            if (routeId is not null && !WesternRouteTable.Instance.Routes.Any(route =>
                route.RouteId == routeId && route.EntryThinker == thinkerId && route.EntryProblem == problemId))
            {
                MegaCrit.Sts2.Core.Logging.Log.Error($"[STS2Philosophers] Invalid opening route {routeId} for {thinkerId}/{problemId}.");
                return;
            }
            // RelicCmd verifies ownership before the shared doctrine and journey are committed.
            await ObtainWesternRelic(problemId, owner);
            RelicModel relic = WesternEntryRelic(problemId);
            RelicModel? owned = owner.GetRelicById(relic.Id);
            if (owned is null) return;
            if (owned is PlatoCivicSeal seal)
                seal.ConfigureVariant(string.Equals(routeId, "SYMPATHY_AND_PUBLIC_ACTION", StringComparison.Ordinal)
                    ? PlatoCivicSealVariant.Exchange
                    : PlatoCivicSealVariant.Division);
            if (owned is DescartesThinkingLens lens)
                lens.ConfigureVariant(routeId switch
                {
                    "EXPERIENCE_AND_SELF" => DescartesLensVariant.Empirical,
                    "AUTONOMY_AND_HISTORY" => DescartesLensVariant.Legislation,
                    "APPEARANCE_AND_INTERPRETATION" => DescartesLensVariant.Intuition,
                    "UNCONSCIOUS_AND_NORM" => DescartesLensVariant.Subtlety,
                    _ => DescartesLensVariant.None,
                });
            if (owned is AristotleCategoryTablet tablet)
                tablet.ConfigureVariant(routeId switch
                {
                    "FORMAL_LANGUAGE" => AristotleTabletVariant.Reference,
                    "ORDINARY_SPEECH" => AristotleTabletVariant.Diagram,
                    "STRUCTURE_AND_EXCLUSION" => AristotleTabletVariant.Contrast,
                    _ => AristotleTabletVariant.None,
                });
            if (owned is RousseauUncarvedStone stone)
                stone.ConfigureVariant(routeId switch
                {
                    "EDUCATION_AND_SITUATION" => RousseauStoneVariant.Equality,
                    "SOCIAL_CRITIQUE" => RousseauStoneVariant.Labor,
                    "GENEALOGY_AND_POWER" => RousseauStoneVariant.Iconoclast,
                    "SOCIAL_KNOWLEDGE" => RousseauStoneVariant.Empirical,
                    "FORTUNE_AND_VIRTUE" => RousseauStoneVariant.Preparedness,
                    _ => RousseauStoneVariant.None,
                });
            if (owned is HeraclitusLyre lyre && resultPage == PhilosophersGazePage.HERACLITUS_LYRE_B_RESULT)
                lyre.ConfigureRedesigned();
            if (owned is SocratesQuestionCup cup)
                cup.ConfigureVariant(resultPage switch
                {
                    PhilosophersGazePage.SOCRATES_CUP_E_RESULT => SocratesCupVariant.Verify,
                    PhilosophersGazePage.SOCRATES_CUP_F_RESULT => SocratesCupVariant.Revise,
                    _ => SocratesCupVariant.None,
                });
            if (owned is SocratesBalanceWeight weight)
                weight.ConfigureVariant(resultPage switch
                {
                    PhilosophersGazePage.SOCRATES_WEIGHT_G_RESULT => SocratesWeightVariant.Motive,
                    PhilosophersGazePage.SOCRATES_WEIGHT_H_RESULT => SocratesWeightVariant.Commit,
                    PhilosophersGazePage.SOCRATES_WEIGHT_I_RESULT => SocratesWeightVariant.Weigh,
                    _ => SocratesWeightVariant.None,
                });
            if (!WesternEntryPolicy.RecordObtained(state, candidates, thinkerId, problemId, relic.Id.Entry, routeId)) return;
            FinishEvent(resultPage is { } page
                ? PageDescription(page)
                : L10NLookup($"{LocalizationPrefix}.WESTERN_{problemId}.result"));
            await SaveRunAfterResolution();
        }
        finally { EndResolution(); }
    }

    private static Task ObtainWesternRelic(string problemId, Player owner) => problemId switch
    {
        "BEING_AND_CHANGE" => RelicCmd.Obtain<HeraclitusLyre>(owner),
        "KNOWLEDGE_AND_DOUBT" => RelicCmd.Obtain<SocratesQuestionCup>(owner),
        "VIRTUE_AND_HAPPINESS" => RelicCmd.Obtain<SocratesBalanceWeight>(owner),
        "FREEDOM_AND_INSTITUTIONS" => RelicCmd.Obtain<PlatoCivicSeal>(owner),
        "SELF_AND_OTHER" => RelicCmd.Obtain<DescartesThinkingLens>(owner),
        "LANGUAGE_AND_MEANING" => RelicCmd.Obtain<AristotleCategoryTablet>(owner),
        "HISTORY_AND_POWER" => RelicCmd.Obtain<RousseauUncarvedStone>(owner),
        _ => throw new ArgumentOutOfRangeException(nameof(problemId)),
    };

    private static RelicModel WesternEntryRelic(string problemId) => problemId switch
    {
        "BEING_AND_CHANGE" => ModelDb.Relic<HeraclitusLyre>(),
        "KNOWLEDGE_AND_DOUBT" => ModelDb.Relic<SocratesQuestionCup>(),
        "VIRTUE_AND_HAPPINESS" => ModelDb.Relic<SocratesBalanceWeight>(),
        "FREEDOM_AND_INSTITUTIONS" => ModelDb.Relic<PlatoCivicSeal>(),
        "SELF_AND_OTHER" => ModelDb.Relic<DescartesThinkingLens>(),
        "LANGUAGE_AND_MEANING" => ModelDb.Relic<AristotleCategoryTablet>(),
        "HISTORY_AND_POWER" => ModelDb.Relic<RousseauUncarvedStone>(),
        _ => throw new ArgumentOutOfRangeException(nameof(problemId)),
    };
}
