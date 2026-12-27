using System.Security.Cryptography;
using System.Text;

namespace KargonomiDesktop.Security;

public static class DataProtector
{
    private static readonly byte[] Entropy = "Kargonomi.Desktop.v1"u8.ToArray();

    public static byte[] Protect(string value)
    {
        var plain = Encoding.UTF8.GetBytes(value);
        try
        {
            return ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public static string Unprotect(byte[] value)
    {
        var plain = ProtectedData.Unprotect(value, Entropy, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }
}
