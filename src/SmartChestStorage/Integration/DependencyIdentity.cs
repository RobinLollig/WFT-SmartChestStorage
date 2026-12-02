using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace SmartChestStorage.Integration;

internal static class DependencyIdentity
{
    internal const string VPlusSha256 = "9f6070177a0c58a2edb598b78a7e444dab533d87855c5ecc476e2be244aaae6b";
    internal const string FilterSha256 = "4c8daf21d204fea3a743bf8c98ead59238a1ee7ee1eae709df3691f23fc0ecbe";

    internal static void RequireHash(Assembly assembly, string expected)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(assembly.Location);
        string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            throw new InvalidOperationException("Unverified binary for " + assembly.GetName().Name + ". This build supports the recorded official package only.");
    }
}
