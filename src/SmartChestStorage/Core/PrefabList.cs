using System;
using System.Collections.Generic;

namespace SmartChestStorage.Core;

internal static class PrefabList
{
    internal static HashSet<string> Parse(string value)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in (value ?? "").Replace(';', ',').Split(','))
        {
            string id = part.Trim();
            if (id.Length > 0) result.Add(id);
        }
        return result;
    }
}
