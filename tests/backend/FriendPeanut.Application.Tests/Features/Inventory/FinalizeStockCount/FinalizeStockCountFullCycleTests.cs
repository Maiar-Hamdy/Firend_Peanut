using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Inventory.FinalizeStockCount;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory.FinalizeStockCount;

public class FinalizeStockCountFullCycleTests
{
    private readonly Mock<IRepository<StockCount>> _countRepo = new();
    private readonly Mock<IStockBalanceRepository> _balanceRepo = new();
    private readonly Mock<IRepository<StockDocument>> _docRepo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private FinalizeStockCountHandler CreateHandler() =>
        new(_countRepo.Object, _balanceRepo.Object, _docRepo.Object, _uow.Object);

    [Fact]
    public async Task HandleAsync_WithPositiveVariance_CreatesReceiptAdjustmentAndUpdatesBalance()
    {
        var warehouseId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var count = new StockCount(Guid.NewGuid()) { WarehouseId = warehouseId, Status = StockCountStatus.Draft };
        count.AddLine(itemId, 120m);

        var balance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, null, 100m);

        _countRepo.Setup(r => r.GetByIdAsync(count.Id, It.IsAny<CancellationToken>())).ReturnsAsync(count);
        _balanceRepo.Setup(r => r.GetByItemWarehouseLotAsync(itemId, warehouseId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balance);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().HandleAsync(new FinalizeStockCountCommand(count.Id, Guid.NewGuid(), true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        balance.OnHandQuantity.Value.Should().Be(120m);
        count.Status.Should().Be(StockCountStatus.Completed);
        _docRepo.Verify(d => d.AddAsync(It.Is<StockDocument>(s => s.DocumentType == StockDocumentType.Receipt), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithZeroVariance_CompletesWithoutAdjustmentDocument()
    {
        var warehouseId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var count = new StockCount(Guid.NewGuid()) { WarehouseId = warehouseId, Status = StockCountStatus.Draft };
        count.AddLine(itemId, 50m);

        var balance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, null, 50m);

        _countRepo.Setup(r => r.GetByIdAsync(count.Id, It.IsAny<CancellationToken>())).ReturnsAsync(count);
        _balanceRepo.Setup(r => r.GetByItemWarehouseLotAsync(itemId, warehouseId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balance);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().HandleAsync(new FinalizeStockCountCommand(count.Id, Guid.NewGuid(), true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
        count.Status.Should().Be(StockCountStatus.Completed);
        _docRepo.Verify(d => d.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
