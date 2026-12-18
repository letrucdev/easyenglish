namespace EasyEnglish.Core.Ai;

// Names of the encrypted API key files: one per provider row and vendor (D70).
public static class ApiKeyFiles
{
    public const string Extension = ".bin";
    private const char Separator = '-';

    // The vendor is part of the name, so switching a row to another vendor never sends it the previous vendor's key.
    public static string For(string rowId, AiProvider provider) => $"{rowId}{Separator}{provider}{Extension}";

    // Before D70 there was one key file per vendor.
    public static string Legacy(AiProvider provider) => provider + Extension;

    // Each vendor's old file moves to the first row of that vendor.
    public static IReadOnlyList<(string From, string To)> LegacyMoves(IEnumerable<(string Id, AiProvider Provider)> rows) =>
        rows.GroupBy(r => r.Provider).Select(g => (Legacy(g.Key), For(g.First().Id, g.Key))).ToList();

    // Row files whose row no longer exists; old per-vendor files wait for LegacyMoves and are left alone.
    public static IReadOnlyList<string> Orphans(IEnumerable<string> fileNames, IEnumerable<string> rowIds)
    {
        AiProvider[] providers = Enum.GetValues<AiProvider>();
        HashSet<string> kept = rowIds.SelectMany(id => providers.Select(p => For(id, p))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        kept.UnionWith(providers.Select(Legacy));
        return fileNames.Where(f => f.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) && !kept.Contains(f)).ToList();
    }
}
