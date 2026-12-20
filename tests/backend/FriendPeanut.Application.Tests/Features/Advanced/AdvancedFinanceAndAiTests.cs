using FriendPeanut.Domain.Finance.Advanced;
using FriendPeanut.Domain.Ai;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Advanced;

public class AdvancedFinanceAndAiTests
{
    [Fact]
    public void AssetRegister_DisposeAsset_MarksInactive()
    {
        var asset = new AssetRegister(Guid.NewGuid(), "AST-001", "Test Server", 5000m, DateTime.UtcNow);
        asset.DisposeAsset();
        asset.IsActive.Should().BeFalse();
    }

    [Fact]
    public void AiConversation_EnsureOwner_WhenDifferentUser_ThrowsDomainException()
    {
        var owner = Guid.NewGuid();
        var intruder = Guid.NewGuid();
        var conv = new AiConversation(Guid.NewGuid(), owner);

        var act = () => conv.EnsureOwner(intruder);
        act.Should().Throw<DomainException>().WithMessage("*another user*");
    }

    [Fact]
    public void PartnerCapitalMovement_WhenNegativeAmount_ThrowsDomainException()
    {
        var act = () => new PartnerCapitalMovement(Guid.NewGuid(), Guid.NewGuid(), -100m, "Withdrawal", DateTime.UtcNow, null);
        act.Should().Throw<DomainException>().WithMessage("*positive*");
    }
}
