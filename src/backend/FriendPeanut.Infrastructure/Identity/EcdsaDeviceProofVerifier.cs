using System;
using System.Security.Cryptography;
using System.Text;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// AUTH-06: Verifies asymmetric ECDSA P-256 device proofs signed over "deviceId|nonce|timestampUtc".
/// Fails closed on expired, malformed, or invalid signatures.
/// </summary>
public sealed class EcdsaDeviceProofVerifier
{
    public bool Verify(
        string publicKeySpkiBase64,
        string deviceId,
        string nonce,
        DateTimeOffset timestampUtc,
        string signatureBase64,
        DateTimeOffset serverUtcNow,
        TimeSpan? maxClockSkew = null)
    {
        if (string.IsNullOrWhiteSpace(publicKeySpkiBase64) ||
            string.IsNullOrWhiteSpace(deviceId) ||
            string.IsNullOrWhiteSpace(nonce) ||
            string.IsNullOrWhiteSpace(signatureBase64))
        {
            return false;
        }

        var skew = maxClockSkew ?? TimeSpan.FromMinutes(2);
        if ((serverUtcNow - timestampUtc).Duration() > skew)
            return false;

        try
        {
            var publicKeyBytes = Convert.FromBase64String(publicKeySpkiBase64);
            var signatureBytes = Convert.FromBase64String(signatureBase64);
            var payload = Encoding.UTF8.GetBytes($"{deviceId}|{nonce}|{timestampUtc:O}");

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(publicKeyBytes, out _);
            return ecdsa.VerifyData(payload, signatureBytes, HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            // Malformed key, signature or encoding: fail closed. Unexpected exception
            // types are deliberately not swallowed.
            return false;
        }
    }
}
