using FriendPeanut.Domain.Trade;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Trade;

public class TradeDocumentTests
{
    [Fact]
    public void AddLine_WhenDraft_SucceedsAndUpdatesTotal()
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-001", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), "EGP", DateTime.UtcNow);
        doc.AddLine(Guid.NewGuid(), 10m, 50m);
        doc.TotalAmount.Should().Be(500m);
    }

    [Fact]
    public void ApplyAllocation_WhenExceedingBalance_ThrowsDomainException()
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-002", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), "EGP", DateTime.UtcNow);
        doc.AddLine(Guid.NewGuid(), 10m, 100m); // Total 1000
        
        var act = () => doc.ApplyAllocation(1001m);
        act.Should().Throw<DomainException>().WithMessage("*Remaining balance*");
    }

    [Fact]
    public void Submit_WhenEmpty_ThrowsDomainException()
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-003", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), "EGP", DateTime.UtcNow);
        var act = () => doc.Submit();
        act.Should().Throw<DomainException>().WithMessage("*no lines*");
    }
}
