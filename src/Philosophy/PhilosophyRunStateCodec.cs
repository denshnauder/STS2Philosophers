using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace STS2Philosophers;

internal static class PhilosophyRunStateCodec
{
    private static readonly string[] ZenoPropertyNames =
    [
        "zenoRouteFeatureGeneration",
        "zenoRoute",
        "zenoRoutePendingOperation",
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
    };

    public static string Encode(PhilosophyRunState state)
    {
        return Encode(state, state.ZenoRouteValidationCatalog);
    }

    internal static string Encode(PhilosophyRunState state, ZenoRouteValidationCatalog zenoCatalog)
    {
        ValidateDiogenesEntry(state);
        ValidateDiogenesPractice(state);
        ValidateSenecaReview(state);
        ValidateEpictetusPractice(state);
        ValidateMarcusPractice(state);
        ValidatePyrrhoQuestion(state);
        if (state.ZenoRoutePayload.Classification is not (
                ZenoRoutePayloadClassification.PreFeatureLegacy or
                ZenoRoutePayloadClassification.Current))
        {
            throw new InvalidOperationException(
                "The shared run state contains an isolated Zeno payload and must not be rewritten.");
        }

        JsonObject root = JsonSerializer.SerializeToNode(state, JsonOptions)?.AsObject()
            ?? throw new InvalidDataException("The philosophy run state could not be serialized as an object.");
        if (state.ZenoRoutePayload.Classification == ZenoRoutePayloadClassification.Current)
        {
            ZenoRouteFeatureState zenoState = state.ZenoRoutePayload.State
                ?? throw new InvalidDataException("The current Zeno payload did not contain a feature state.");
            string zenoJson = ZenoRouteStateCodec.Encode(zenoState, zenoCatalog);
            using JsonDocument zenoDocument = JsonDocument.Parse(zenoJson);
            foreach (JsonProperty property in zenoDocument.RootElement.EnumerateObject())
            {
                root[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }
        }

        string json = root.ToJsonString(JsonOptions);
        return Convert.ToHexString(Encoding.UTF8.GetBytes(json));
    }

    public static PhilosophyRunState Decode(string encoded)
    {
        return Decode(encoded, ZenoRouteValidationCatalogs.SaveRestore);
    }

    internal static PhilosophyRunState Decode(string encoded, ZenoRouteValidationCatalog zenoCatalog)
    {
        byte[] bytes = Convert.FromHexString(encoded);
        using JsonDocument document = JsonDocument.Parse(bytes);
        PhilosophyRunState state = JsonSerializer.Deserialize<PhilosophyRunState>(bytes, JsonOptions)
            ?? throw new InvalidDataException("The philosophy run state payload was empty.");
        state.NormalizeAfterLoad();
        state.SetZenoRouteValidationCatalog(zenoCatalog);

        string? zenoPayload = ExtractZenoPayload(document.RootElement);
        ZenoRouteDecodeResult zenoResult = ZenoRouteStateCodec.Decode(zenoPayload, zenoCatalog);
        state.RestoreZenoRoutePayload(zenoResult, encoded);
        ValidateDiogenesEntry(state);
        ValidateDiogenesPractice(state);
        ValidateSenecaReview(state);
        ValidateEpictetusPractice(state);
        ValidateMarcusPractice(state);
        ValidatePyrrhoQuestion(state);
        return state;
    }

    private static void ValidatePyrrhoQuestion(PhilosophyRunState state)
    {
        if (state.PyrrhoReportedCrossing is not { } crossing) return;
        if (state.WesternJourney is not { } journey
            || state.SextusOpposedAppearances is not { } sextus
            || state.DescartesMethodicReconstruction is not { } descartes
            || !PyrrhoReportedCrossingFlow.IsRouteConsistent(crossing, journey, sextus, descartes))
            throw new InvalidDataException("The Pyrrho question conflicts with its frozen knowledge route.");
    }

    private static void ValidateMarcusPractice(PhilosophyRunState state)
    {
        if (state.MarcusAureliusCampPractice is not { } practice) return;
        if (practice.IsRedesigned)
        {
            if (state.ZenoCivicChallenge is not { } zeno
                || !MarcusAureliusCampPracticeFlow.IsRedesignedConsistent(practice, zeno))
                throw new InvalidDataException("The redesigned Marcus Aurelius practice conflicts with its Zeno predecessor.");
            return;
        }
        if (state.ZenoRoutePayload.Classification != ZenoRoutePayloadClassification.Current
            || state.ZenoRoutePayload.State?.Route is not { } route
            || state.EpictetusGuidePractice is not { } epictetus
            || !MarcusAureliusCampPracticeFlow.IsRouteConsistent(practice, route, epictetus))
            throw new InvalidDataException("The Marcus Aurelius practice conflicts with its frozen route.");
    }

    private static void ValidateEpictetusPractice(PhilosophyRunState state)
    {
        if (state.EpictetusGuidePractice is not { } practice) return;
        if (state.ZenoRoutePayload.Classification != ZenoRoutePayloadClassification.Current
            || state.ZenoRoutePayload.State?.Route is not { } route
            || state.SenecaDailyReview is not { } seneca
            || !EpictetusGuidePracticeFlow.IsRouteConsistent(practice, route, seneca))
            throw new InvalidDataException("The Epictetus practice conflicts with its frozen route.");
    }

    private static void ValidateSenecaReview(PhilosophyRunState state)
    {
        if (state.SenecaDailyReview is not { } review) return;
        if (state.ZenoRoutePayload.Classification != ZenoRoutePayloadClassification.Current
            || state.ZenoRoutePayload.State?.Route is not { } route
            || state.DiogenesStaySwitchEntry is not { } entry
            || !SenecaDailyReviewFlow.IsRouteConsistent(review, route, entry))
            throw new InvalidDataException("The Seneca review conflicts with its frozen route.");
    }

    private static void ValidateDiogenesPractice(PhilosophyRunState state)
    {
        if (state.DiogenesPractice is { } ledger && !ledger.IsValid())
            throw new InvalidDataException("The Diogenes practice observations are invalid.");
    }

    private static void ValidateDiogenesEntry(PhilosophyRunState state)
    {
        ZenoRouteState? route = state.ZenoRoutePayload.State?.Route;
        ZenoRouteState? candidate = state.ZenoRoutePayload.State?.PendingOperation?.Candidate;
        if (state.DiogenesStaySwitchEntry is not { } entry)
        {
            if (route?.RunId.StartsWith(DiogenesStaySwitchEntryPolicy.RunIdPrefix, StringComparison.Ordinal) == true ||
                route?.Material?.SourceKind == DiogenesStaySwitchEntryPolicy.SourceKind ||
                candidate?.Material?.SourceKind == DiogenesStaySwitchEntryPolicy.SourceKind)
            {
                throw new InvalidDataException("The production Diogenes route lost its frozen entry.");
            }
            return;
        }

        if (!DiogenesStaySwitchEntryPolicy.IsValid(entry) ||
            state.ZenoRoutePayload.Classification != ZenoRoutePayloadClassification.Current ||
            route is null || route.RunId != entry.RunId ||
            route.Material is { } material && material.Digest != entry.Material.Digest ||
            candidate?.Material is { } pendingMaterial && pendingMaterial.Digest != entry.Material.Digest ||
            entry.Closed && route.Stage == ZenoRouteStage.Unresolved)
        {
            throw new InvalidDataException("The Diogenes entry does not match its frozen route.");
        }
    }

    private static string? ExtractZenoPayload(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("The philosophy run state payload was not an object.");
        }

        bool found = false;
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream))
        {
            writer.WriteStartObject();
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (!ZenoPropertyNames.Contains(property.Name, StringComparer.Ordinal))
                {
                    continue;
                }

                found = true;
                writer.WritePropertyName(property.Name);
                property.Value.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        return found ? Encoding.UTF8.GetString(stream.ToArray()) : null;
    }
}
