using System.Security.Cryptography;
using System.Text;

namespace EbaySystem.Core.Security;

/// <summary>
/// Cryptographic password security provider using salted SHA-256 hashing.
/// </summary>
public static class PasswordSecurity
{
    private const int SaltByteSize = 16;

    /// <summary>
    /// Generates a cryptographically secure random salt and computes the SHA-256 hash.
    /// </summary>
    public static (string Hash, string Salt) HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be empty.", nameof(password));

        byte[] saltBytes = new byte[SaltByteSize];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(saltBytes);
        }

        string salt = Convert.ToBase64String(saltBytes);
        string hash = ComputeHash(password, saltBytes);

        return (hash, salt);
    }

    /// <summary>
    /// Computes the SHA-256 hash given a password and byte salt.
    /// </summary>
    public static string ComputeHash(string password, byte[] saltBytes)
    {
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        byte[] combinedBytes = new byte[saltBytes.Length + passwordBytes.Length];

        Buffer.BlockCopy(saltBytes, 0, combinedBytes, 0, saltBytes.Length);
        Buffer.BlockCopy(passwordBytes, 0, combinedBytes, saltBytes.Length, passwordBytes.Length);

        using var sha256 = SHA256.Create();
        byte[] hashBytes = sha256.ComputeHash(combinedBytes);
        return Convert.ToBase64String(hashBytes);
    }

    /// <summary>
    /// Verifies if the supplied plain password matches the stored salted hash.
    /// </summary>
    public static bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(storedSalt))
            return false;

        try
        {
            byte[] saltBytes = Convert.FromBase64String(storedSalt);
            string computedHash = ComputeHash(password, saltBytes);

            // Constant-time comparison to prevent timing attacks
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedHash),
                Encoding.UTF8.GetBytes(storedHash));
        }
        catch
        {
            return false;
        }
    }
}
