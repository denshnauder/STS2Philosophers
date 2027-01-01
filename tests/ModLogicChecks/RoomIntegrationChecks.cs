using System.Text.RegularExpressions;
using STS2Philosophers;

/// <summary>
/// Guards the gap that let twelve delivered rooms ship without dispatch or
/// registration: every state that owns a route completion edge must have its
/// patch reachable from the native question chain and its event registered.
/// </summary>
internal static class RoomIntegrationChecks
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        string root = SourcePaths.FindRepositoryRoot();
        string dispatch = File.ReadAllText(SourcePaths.Find(root, "NativeQuestionNodeEvents.cs"));
        string boundary = File.ReadAllText(SourcePaths.Find(root, "RouteEventMapBoundary.cs"));
        int rooms = 0;
        foreach (string file in SourcePaths.FindAll(root, "*State.cs"))
        {
            string text = File.ReadAllText(file);
            if (!Regex.IsMatch(text, @"CompletionEdgeId = ""WESTERN_EDGE_\d+""")) continue;
            string name = Path.GetFileNameWithoutExtension(file)[..^"State".Length];
            string? patchFile = SourcePaths.TryFind(root, name + "Patch.cs");
            if (patchFile is null) continue;
            string patch = File.ReadAllText(patchFile);
            if (!patch.Contains("TrySelectNative(")) continue;
            rooms++;
            Check(dispatch.Contains($"{name}Patch.TrySelectNative(run)"),
                $"{name}Patch must be reachable from the native question dispatch chain.");
            if (patch.Contains("TrySelectExistingNative("))
                Check(dispatch.Contains($"{name}Patch.TrySelectExistingNative(run)"),
                    $"{name}Patch must restore its open instance through the native dispatch chain.");
            Check(boundary.Contains($"or {name}") || boundary.Contains($"or {name} "),
                $"{name} must be registered as a route event.");
            string? eventFile = SourcePaths.TryFind(root, name + ".cs");
            if (eventFile is not null)
            {
                Match active = Regex.Match(File.ReadAllText(eventFile), @"IsActiveEvent\(run, this, (\d+)\)");
                string? policyFile = SourcePaths.TryFind(root, name + "TriggerPolicy.cs");
                if (policyFile is null) continue;
                Match gate = Regex.Match(File.ReadAllText(policyFile),
                    @"CurrentActIndex != (\d+)");
                if (active.Success && gate.Success)
                    Check(active.Groups[1].Value == gate.Groups[1].Value,
                        $"{name} checks act index {active.Groups[1].Value} while its trigger gate inserts at {gate.Groups[1].Value}.");
            }
        }
        Check(rooms >= 45, $"The room integration scan must see the delivered rooms (saw {rooms}).");
    }
}
