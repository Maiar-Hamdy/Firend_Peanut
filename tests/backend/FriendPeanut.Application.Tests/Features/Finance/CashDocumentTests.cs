using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance;

public class CashDocumentTests
{
    [Fact]
    public void Constructor_NegativeAmount_ThrowsDomainException()
    {
        var act = () => new CashDocument(Guid.NewGuid(), "C-001", CashDocumentType.Receipt, Guid.NewGuid(), null, null, -100m, "EGP", DateTime.UtcNow, Guid.NewGuid(), "Test");
        act.Should().Throw<DomainException>().WithMessage("*positive*");
    }

    [Fact]
    public void Post_WithoutApprove_ThrowsDomainException()
    {
        var doc = new CashDocument(Guid.NewGuid(), "C-002", CashDocumentType.Payment, Guid.NewGuid(), null, null, 100m, "EGP", DateTime.UtcNow, Guid.NewGuid(), "Test");
        var act = () => doc.Post();
        act.Should().Throw<DomainException>().WithMessage("*Only approved*");
    }

    [Fact]
    public void Cancel_AfterPost_ThrowsDomainException()
    {
        var doc = new CashDocument(Guid.NewGuid(), "C-003", CashDocumentType.Receipt, Guid.NewGuid(), null, null, 100m, "EGP", DateTime.UtcNow, Guid.NewGuid(), "Test");
        doc.Approve();
        doc.Post();
        var act = () => doc.Cancel();
        act.Should().Throw<DomainException>().WithMessage("*cannot be cancelled*");
    }
}
