using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace STS2Philosophers;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    private const string HarmonyId = "localdeveloper.sts2minimalmod.philosophersgaze";
    private static int _harmonyInitialized;

    public static void Initialize()
    {
        PhilosophyRunStateRitsuStore.Initialize();
        RitsuRunPersistenceProbe.Initialize();

        EventRelicRegistry.Register();

        if (Interlocked.Exchange(ref _harmonyInitialized, 1) == 0)
        {
            new Harmony(HarmonyId).PatchAll(typeof(Entry).Assembly);
        }

        Log.Info("[STS2Philosophers] Initialized successfully. Confucian, Mohist, and Daoist relic prototypes are available for singleplayer testing.");
    }
}
