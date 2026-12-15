using System.Security.Cryptography;
using System.Text;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.Core.Ai;

namespace EasyEnglish.App.Settings;

// API keys encrypted with DPAPI for the current Windows user (decision D17).
public sealed class DpapiKeyStore : IApiKeyStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("EasyEnglish.ApiKeys.v1");

    public string? GetKey(AiProvider provider)
    {
        string file = KeyFile(provider);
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

    public static bool HasKey(AiProvider provider) => File.Exists(KeyFile(provider));

    public static void SetKey(AiProvider provider, string? key)
    {
        string file = KeyFile(provider);
        if (string.IsNullOrWhiteSpace(key))
        {
            File.Delete(file);
            return;
        }

        Directory.CreateDirectory(AppPaths.KeysFolder);
        byte[] cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(file, cipher);
    }

    private static string KeyFile(AiProvider provider) => Path.Combine(AppPaths.KeysFolder, $"{provider}.bin");
}