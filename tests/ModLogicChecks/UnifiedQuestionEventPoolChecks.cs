using STS2Philosophers;

internal static class UnifiedQuestionEventPoolChecks
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        // 1. Zero philosophy candidates always returns -1 (vanilla).
        for (int v = 0; v <= 10; v++)
        {
            Check(UnifiedQuestionEventPool.PickSlot(v, 0, 12345UL, 0, 1, 1, 2, 0) == -1,
                "Zero philosophy candidates must always return -1 (vanilla).");
        }

        // 2. 8 vanilla + 1 philosophy => total 9; indices 0..7 vanilla, 8 philosophy.
        int observedTotal = 0;
        for (int idx = 0; idx < 9; idx++)
        {
            int captured = idx;
            int slot = UnifiedQuestionEventPool.PickSlot(8, 1, 999UL, 0, 2, 1, 3, 1, total =>
            {
                observedTotal = total;
                return captured;
            });
            Check(observedTotal == 9, "8 vanilla + 1 philosophy must form a 9-slot pool.");
            if (idx < 8)
                Check(slot == -1, $"Slot {idx} of 9 must keep vanilla.");
            else
                Check(slot == 0, $"Slot {idx} of 9 must pick philosophy candidate 0.");
        }

        // 3. 8 vanilla + 2 philosophy => total 10; indices 0..7 vanilla, 8 -> 0, 9 -> 1.
        for (int idx = 0; idx < 10; idx++)
        {
            int captured = idx;
            int slot = UnifiedQuestionEventPool.PickSlot(8, 2, 999UL, 0, 2, 1, 3, 1, total =>
            {
                Check(total == 10, "8 vanilla + 2 philosophy must form a 10-slot pool.");
                return captured;
            });
            if (idx < 8) Check(slot == -1, $"Slot {idx} of 10 must keep vanilla.");
            else Check(slot == idx - 8, $"Slot {idx} of 10 must pick philosophy candidate {idx - 8}.");
        }

        // 4. Deterministic by run seed and node key.
        int first = UnifiedQuestionEventPool.PickSlot(8, 2, 0xCAFEBABEUL, 0, 3, 2, 4, 1);
        int second = UnifiedQuestionEventPool.PickSlot(8, 2, 0xCAFEBABEUL, 0, 3, 2, 4, 1);
        Check(first == second, "Same seed and node coordinates must deterministically pick the same slot.");

        // 5. Uniform distribution across 10,000 seeds for V=8, P=2 (expected: 80% vanilla, 10% p0, 10% p1).
        int vanillaWins = 0, p0Wins = 0, p1Wins = 0;
        const int trials = 10000;
        for (ulong seed = 1; seed <= trials; seed++)
        {
            int slot = UnifiedQuestionEventPool.PickSlot(8, 2, seed, 0, 1, 0, 2, 0);
            if (slot == -1) vanillaWins++;
            else if (slot == 0) p0Wins++;
            else if (slot == 1) p1Wins++;
            else throw new InvalidOperationException("Unexpected slot " + slot);
        }
        Check(vanillaWins is >= 7700 and <= 8300, $"Vanilla frequency out of uniform range: {vanillaWins}/{trials}.");
        Check(p0Wins is >= 850 and <= 1150, $"Philosophy 0 frequency out of uniform range: {p0Wins}/{trials}.");
        Check(p1Wins is >= 850 and <= 1150, $"Philosophy 1 frequency out of uniform range: {p1Wins}/{trials}.");

        Console.WriteLine("Unified question event pool checks passed: 0/1/2 philosophy candidates, exact 1/(V+P) slot mapping, seed determinism, and uniform distribution.");
    }
}
