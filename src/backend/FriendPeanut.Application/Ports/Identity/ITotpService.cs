namespace FriendPeanut.Application.Ports.Identity;

public interface ITotpService
{
    string GenerateSecretKey();
    string GetQrCodeUri(string secretKey, string issuer, string accountName);
    bool ValidateTotp(string secretKey, string totpCode, out long timeStepUsed);
}

