using System.Security.Cryptography;
using System.Text;

using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.Settings;

// API keys encrypted with DPAPI for the current Windows user (decision D17 revised), one file per provider row and vendor (D70).
public sealed class DpapiKeyStore(string folder) : IApiKeyStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("EasyEnglish.ApiKeys.v1");

    public string? GetKey(string providerId, AiProvider provider)
    {
        string file = KeyFile(providerId, provider);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            byte[] plain = ProtectedData.Unprotect(File.ReadAllBytes(file), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException)
        {
            // Unreadable for this user (for example copied from another account): treat as not set.
            return null;
        }
    }

    public bool HasKey(string providerId, AiProvider provider) => File.Exists(KeyFile(providerId, provider));

    public void SetKey(string providerId, AiProvider provider, string? key)
    {
        string file = KeyFile(providerId, provider);
        if (string.IsNullOrWhiteSpace(key))
        {
            File.Delete(file);
            return;
        }

        Directory.CreateDirectory(folder);
        byte[] cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(file, cipher);
    }

    public void RemoveRow(string providerId)
    {
        foreach (AiProvider provider in Enum.GetValues<AiProvider>())
        {
            File.Delete(KeyFile(providerId, provider));
        }
    }

    // Before D70 there was one key file per provider type; it moves to the first row of that type.
    public void MoveLegacyKeys(IEnumerable<ProviderSetting> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach ((string from, string to) in ApiKeyFiles.LegacyMoves(rows.Select(r => (r.Id!, r.Provider))))
        {
            string legacy = Path.Combine(folder, from);
            string target = Path.Combine(folder, to);
            if (File.Exists(legacy) && !File.Exists(target))
            {
                File.Copy(legacy, target);
                File.Delete(legacy);
            }
        }
    }

    // Keys of rows that are gone (D70): settings written before every removal deleted its keys left some behind.
    public void RemoveOrphans(IEnumerable<string> rowIds)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        IEnumerable<string> names = Directory.EnumerateFiles(folder).Select(Path.GetFileName).OfType<string>();
        foreach (string orphan in ApiKeyFiles.Orphans(names, rowIds))
        {
            File.Delete(Path.Combine(folder, orphan));
        }
    }

    private string KeyFile(string providerId, AiProvider provider) => Path.Combine(folder, ApiKeyFiles.For(providerId, provider));
}
