using System.Collections.Generic;

namespace SmartChestStorage.Core;

internal sealed class DecisionBudget
{
    private readonly HashSet<string> seen = new HashSet<string>();
    private readonly int limit;
    public int Suppressed { get; private set; }

    public DecisionBudget(int limit = 40) { this.limit = limit; }

    public bool Allow(string key)
    {
        if (!seen.Add(key)) return false;
        if (seen.Count <= limit) return true;
        Suppressed++;
        return false;
    }
}
