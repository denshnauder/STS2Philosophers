namespace STS2Philosophers;

/// <summary>
/// Pure equal-probability unified question event pool policy (ENC-205).
/// When a real map '?' node natively resolves to an Event, all V currently eligible
/// vanilla events and all P distinct currently eligible philosophy question events
/// share one pool where each distinct event has exact probability 1 / (V + P).
/// Because the native act queue already chose nextEvent uniformly from the V eligible
/// vanilla events (each with probability 1 / V), keeping nextEvent with probability
/// V / (V + P) and choosing philosophy candidate j with probability 1 / (V + P)
/// gives every distinct vanilla and philosophy event exact probability 1 / (V + P)
/// without consuming any native RNG rolls or mutating the native event queue.
/// </summary>
internal static class UnifiedQuestionEventPool
{
    /// <summary>
    /// Returns -1 when the vanilla event (nextEvent) wins, or a 0-based index
    /// into the sorted distinct philosophy candidates list [0, philosophyCount).
    /// </summary>
    public static int PickSlot(
        int vanillaCount,
        int philosophyCount,
        ulong seed,
        int actIndex,
        int row,
        int col,
        int floor,
        int visitedCount,
        Func<int, int>? customSelector = null)
    {
        if (philosophyCount <= 0) return -1;
        int effectiveVanilla = Math.Max(1, vanillaCount);
        int total = effectiveVanilla + philosophyCount;
        int roll;
        if (customSelector is not null)
        {
            roll = customSelector(total);
            if (roll < 0 || roll >= total)
                roll = ((roll % total) + total) % total;
        }
        else
        {
            ulong hash = MixNodeKey(seed, actIndex, row, col, floor, visitedCount);
            // Bias-free 64-bit Lemire reduction: maps [0, 2^64) uniformly to [0, total).
            roll = (int)(((UInt128)hash * (ulong)total) >> 64);
        }

        return roll < effectiveVanilla ? -1 : roll - effectiveVanilla;
    }

    public static ulong MixNodeKey(ulong seed, int actIndex, int row, int col, int floor, int visitedCount)
    {
        ulong x = seed ^ 0x9E3779B97F4A7C15UL;
        x = SplitMix64(x ^ (ulong)(uint)actIndex);
        x = SplitMix64(x ^ (((ulong)(uint)row << 32) | (uint)col));
        x = SplitMix64(x ^ (((ulong)(uint)floor << 32) | (uint)visitedCount));
        return SplitMix64(x);
    }

    private static ulong SplitMix64(ulong z)
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
