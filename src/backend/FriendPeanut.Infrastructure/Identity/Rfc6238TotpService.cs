using System;
using FriendPeanut.Application.Ports.Identity;
using OtpNet;

namespace FriendPeanut.Infrastructure.Identity;

public class Rfc6238TotpService : ITotpService
{
    public string GenerateSecretKey()
    {
        var key = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(key);
    }

    public string GetQrCodeUri(string secretKey, string issuer, string accountName)
    {
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var encodedAccount = Uri.EscapeDataString(accountName);
        return "otpauth://totp/" + encodedIssuer + ":" + encodedAccount + "?secret=" + secretKey + "&issuer=" + encodedIssuer;
    }

    public bool ValidateTotp(string secretKey, string totpCode, out long timeStepUsed)
    {
        var key = Base32Encoding.ToBytes(secretKey);
        var totp = new Totp(key);
        return totp.VerifyTotp(totpCode, out timeStepUsed, new VerificationWindow(previous: 1, future: 1));
    }
}

