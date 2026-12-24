using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2Philosophers;

internal static class GorgiasSpeechInquiryPatch
{
    internal static Task InsertAtBoundaryAsync() => Task.CompletedTask;

    // Resume an allocated record at a real node; never create or reserve another instance.
    internal static EventModel? TrySelectExistingNative(RunState run)
    {
        RunManager manager = RunManager.Instance;
        if (FixedEntryScope.Active || !NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        WesternJourneyState? journey = shared.WesternJourney;
        GorgiasSpeechInquiryState? saved = shared.GorgiasSpeechInquiry;
        if (saved is null || saved.Closed || !saved.IsUsable()) return null;
        GorgiasSpeechInquiry? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        if (saved.IsRedesigned)
        {
            return run.CurrentActIndex == 0 && journey is not null
                && GorgiasSpeechInquiryFlow.IsJourneyConsistent(saved, journey)
                ? canonical : null;
        }

        var player = run.Players[0];
        if (player.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>()) is not AristotleCategoryTablet { CanOfferNativeQuestion: true } carrier
            || shared.CurrentDoctrine?.DoctrineId != carrier.Id.Entry) return null;
        ActBehaviorState? behavior = shared.ActBehaviorStates.GetValueOrDefault(run.CurrentActIndex);
        GorgiasSpeechInquiryTriggerContext context = new(
            manager.IsInProgress,
            NativeQuestionNodeEvents.IsEntry(run),
            run.Players.Count == 1,
            run.CurrentActIndex,
            NativeQuestionNodeEvents.CombatCount(behavior),
            journey?.CurrentNodeId,
            journey?.LastFixedAct ?? 0,
            journey is not null && !journey.ResolvedQuestionActs.Contains(1),
            player?.GetRelicById(ModelDb.GetId<AristotleCategoryTablet>()) is not null,
            saved is not null,
            saved?.IsUsable() == true,
            saved?.Closed == true,
            canonical is not null);
        if (!GorgiasSpeechInquiryTriggerPolicy.ShouldInsert(context)) return null;

        if (shared.GorgiasSpeechInquiry is not { } active || journey is null
            || !GorgiasSpeechInquiryFlow.IsJourneyConsistent(active, journey))
            return null;
        return canonical;
    }

    // ENC-233: Redesigned Act 1 ? Gorgias on Aristotle Reference branch.
    internal static EventModel? TrySelectNative(RunState run)
    {
        if (FixedEntryScope.Active || !NativeQuestionNodeEvents.IsEntry(run) || run.Players.Count != 1) return null;
        if (run.CurrentActIndex != 0) return null;
        if (!PhilosophyRunStateService.TryGet(run, out PhilosophyRunState? shared) || shared is null) return null;
        if (shared.WesternJourney is not { } journey) return null;
        if (shared.GorgiasSpeechInquiry is { Closed: true }) return null;
        // Mutually exclusive with Act 1 ? Frege.
        if (shared.FregeSense is not null) return null;

        bool hasReferenceTablet = run.Players[0].Relics.OfType<AristotleCategoryTablet>()
            .Any(relic => relic.ResolveVariant() == AristotleTabletVariant.Reference);
        if (!hasReferenceTablet) return null;

        GorgiasSpeechInquiry? canonical = TryGetCanonicalEvent();
        if (canonical is null || run.VisitedEventIds.Contains(canonical.Id)) return null;

        var candidate = shared.GorgiasSpeechInquiry
            ?? GorgiasSpeechInquiryState.CreateRedesigned($"GORGIAS_SPEECH_INQUIRY:{run.Rng.Seed}:1");
        if (!GorgiasSpeechInquiryFlow.IsJourneyConsistent(candidate, journey)) return null;
        shared.GorgiasSpeechInquiry = candidate;
        Log.Info("[STS2Philosophers] Presenting redesigned Act 1 question Gorgias.");
        return canonical;
    }

    private static GorgiasSpeechInquiry? TryGetCanonicalEvent()
    {
        try { return ModelDb.Event<GorgiasSpeechInquiry>(); }
        catch (Exception exception)
        {
            Log.Error($"[STS2Philosophers] GorgiasSpeechInquiry is unavailable: {exception}");
            return null;
        }
    }
}
