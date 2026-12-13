using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace BiblioApp.Services;

public static class HashUtil
{
    private const int Iterations = 310_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static string HashPassword(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash, out bool needsUpgrade)
    {
        needsUpgrade = false;
        if (storedHash.StartsWith("pbkdf2-sha256$", StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int iterations)) return false;
            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException) { return false; }
        }

        // Legacy import: the old app stored unsalted SHA-256 digests. Upgrade after successful login.
        if (storedHash.Length != 64 || !storedHash.All(Uri.IsHexDigit)) return false;
        var legacy = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        var expectedLegacy = Convert.FromHexString(storedHash);
        bool verified = CryptographicOperations.FixedTimeEquals(legacy, expectedLegacy);
        needsUpgrade = verified;
        return verified;
    }
}
