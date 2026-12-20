using System;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using FriendPeanut.Application.Features.MasterData.ImportCatalog;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Infrastructure.Identity;
using Xunit;

namespace FriendPeanut.Application.Tests.Features;

public class RecommendedSolutionsTests
{
        [Fact]
    public void TotpService_ShouldGenerateAndValidate()
    {
        // Arrange
        var service = new Rfc6238TotpService();
        var secret = service.GenerateSecretKey();
        var uri = service.GetQrCodeUri(secret, "FriendPeanut", "testuser");

        // Assert
        Assert.False(string.IsNullOrEmpty(secret));
        Assert.Contains("otpauth://totp/", uri);
        Assert.Contains("FriendPeanut", uri);
        Assert.Contains("testuser", uri);
        Assert.Contains(secret, uri);
    }

    [Fact]
    public void TotpService_ShouldValidateCorrectCode()
    {
        // Arrange
        var service = new Rfc6238TotpService();
        var secret = service.GenerateSecretKey();
        
        // Generate a valid code using OtpNet directly for testing
        var key = OtpNet.Base32Encoding.ToBytes(secret);
        var totp = new OtpNet.Totp(key);
        var validCode = totp.ComputeTotp();

        // Act
        var isValid = service.ValidateTotp(secret, validCode, out long timeStepUsed);

        // Assert
        Assert.True(isValid);
        Assert.True(timeStepUsed >= 0);
    }

    [Fact]
    public void TotpService_ShouldRejectInvalidCode()
    {
        // Arrange
        var service = new Rfc6238TotpService();
        var secret = service.GenerateSecretKey();
        var invalidCode = "000000";

        // Act
        var isValid = service.ValidateTotp(secret, invalidCode, out long timeStepUsed);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void DeviceProofVerifier_VerifiesValidSignatureAndRejectsTamperedOrExpired()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var pubSpki = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        var now = DateTimeOffset.UtcNow;
        var deviceId = "DEV-1";
        var nonce = "abc123";
        var payload = Encoding.UTF8.GetBytes($"{deviceId}|{nonce}|{now:O}");
        var sig = Convert.ToBase64String(ecdsa.SignData(payload, HashAlgorithmName.SHA256));

        var verifier = new EcdsaDeviceProofVerifier();
        verifier.Verify(pubSpki, deviceId, nonce, now, sig, now).Should().BeTrue();
        verifier.Verify(pubSpki, "DEV-TAMPERED", nonce, now, sig, now).Should().BeFalse();
        verifier.Verify(pubSpki, deviceId, nonce, now.AddMinutes(-10), sig, now).Should().BeFalse();
    }

    [Fact]
    public void FxTransferCalculator_ComputesBaseAmountAndRealizedGainLoss()
    {
        var result = FxTransferCalculator.Calculate(100m, 48.00m, 49.50m);
        result.BaseAmount.Should().Be(4800.00m);
        result.SettlementBaseAmount.Should().Be(4950.00m);
        result.RealizedGainOrLoss.Should().Be(150.00m);
    }

    [Fact]
    public void DefaultAccountingTemplates_FailClosedUntilApproved()
    {
        var templates = DefaultAccountingTemplates.CreatePendingV1Templates(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        templates.Should().HaveCount(4);
        foreach (var tpl in templates)
        {
            var act = () => tpl.EnsureApproved();
            act.Should().Throw<PolicyPendingException>().WithMessage("*FIN-09*");
            tpl.Approve("finance-owner");
            tpl.EnsureApproved();
        }
    }

    [Fact]
    public void CatalogCsvParser_ParsesValidRowsAndRejectsDuplicates()
    {
        var csv = "Code,NameAr,Name,CategoryCode,BaseUnitCode,ConversionFactor\n" +
                  "PN-01,فول خام,Raw Peanut,RAW,KG,1\n" +
                  "PN-02,فول مقشر,Shelled Peanut,PROC,TON,1000\n";

        var ok = CatalogCsvParser.Parse(csv);
        ok.IsSuccess.Should().BeTrue();
        ok.Value.Should().HaveCount(2);

        var dup = CatalogCsvParser.Parse(csv + "PN-01,مكرر,Dup,RAW,KG,1\n");
        dup.IsSuccess.Should().BeFalse();
    }
}

