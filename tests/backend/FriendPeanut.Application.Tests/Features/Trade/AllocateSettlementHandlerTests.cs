using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Trade;

public class AllocateSettlementHandlerTests
{
    private readonly Mock<ITradeDocumentRepository> _tradeRepo = new();
    private readonly Mock<ISettlementRepository> _settlementRepo = new();
    private readonly Mock<ICashDocumentSettlementRepository> _cashRepo = new();

    private AllocateSettlementHandler CreateHandler() => new(_tradeRepo.Object, _settlementRepo.Object, _cashRepo.Object);

    private static TradeDocument CreatePostedTrade(decimal unitPrice = 100m, string currency = "EGP")
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-1", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), currency, DateTime.UtcNow);
        doc.AddLine(Guid.NewGuid(), 10m, unitPrice);
        doc.Submit();
        doc.Approve();
        doc.Post();
        return doc;
    }

    private static CashDocument CreatePostedCash(decimal amount = 1000m, string currency = "EGP")
    {
        var doc = new CashDocument(Guid.NewGuid(), "CASH-1", CashDocumentType.Receipt, Guid.NewGuid(), null, null, amount, currency, DateTime.UtcNow, Guid.NewGuid(), "Receipt");
        doc.Approve();
        doc.Post();
        return doc;
    }

    [Fact]
    public async Task HandleAsync_WithValidPostedDocuments_AddsSettlement()
    {
        var trade = CreatePostedTrade(100m, "EGP");
        var cash = CreatePostedCash(500m, "EGP");
        _tradeRepo.Setup(r => r.GetByIdAsync(trade.Id, It.IsAny<CancellationToken>())).ReturnsAsync(trade);
        _cashRepo.Setup(r => r.GetCashDocumentByIdAsync(cash.Id, It.IsAny<CancellationToken>())).ReturnsAsync(cash);

        await CreateHandler().HandleAsync(new AllocateSettlementCommand(trade.Id, cash.Id, 400m), CancellationToken.None);

        trade.AllocatedAmount.Should().Be(400m);
        _settlementRepo.Verify(r => r.AddAsync(It.IsAny<Settlement>(), It.IsAny<CancellationToken>()), Times.Once);
        _tradeRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithCurrencyMismatch_ThrowsDomainException()
    {
        var trade = CreatePostedTrade(100m, "EGP");
        var cash = CreatePostedCash(500m, "USD");
        _tradeRepo.Setup(r => r.GetByIdAsync(trade.Id, It.IsAny<CancellationToken>())).ReturnsAsync(trade);
        _cashRepo.Setup(r => r.GetCashDocumentByIdAsync(cash.Id, It.IsAny<CancellationToken>())).ReturnsAsync(cash);

        var act = () => CreateHandler().HandleAsync(new AllocateSettlementCommand(trade.Id, cash.Id, 100m), CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>().WithMessage("*Currency mismatch*");
    }

    [Fact]
    public async Task HandleAsync_ExceedingCashDocumentAmount_ThrowsDomainException()
    {
        var trade = CreatePostedTrade(100m, "EGP");
        var cash = CreatePostedCash(200m, "EGP");
        _tradeRepo.Setup(r => r.GetByIdAsync(trade.Id, It.IsAny<CancellationToken>())).ReturnsAsync(trade);
        _cashRepo.Setup(r => r.GetCashDocumentByIdAsync(cash.Id, It.IsAny<CancellationToken>())).ReturnsAsync(cash);

        var act = () => CreateHandler().HandleAsync(new AllocateSettlementCommand(trade.Id, cash.Id, 300m), CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>().WithMessage("*Cash document amount*");
    }
}
