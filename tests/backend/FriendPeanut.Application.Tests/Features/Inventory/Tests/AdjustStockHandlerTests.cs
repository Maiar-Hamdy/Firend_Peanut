using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Inventory.AdjustStock;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.Inventory.Tests;

public class AdjustStockHandlerTests
{
    private readonly Mock<IStockBalanceRepository> _balanceRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly AdjustStockHandler _handler;

    public AdjustStockHandlerTests()
    {
        _balanceRepoMock = new Mock<IStockBalanceRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new AdjustStockHandler(_balanceRepoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenBalanceExistsAndPositive_ShouldAddQuantity()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var adjustedBy = Guid.NewGuid();
        
        // AdjustStockCommand: (ItemId, WarehouseId, LotId, AdjustmentAmount, AdjustedBy, Reason)
        var command = new AdjustStockCommand(
            itemId,
            warehouseId,
            null,           // LotId
            50m,            // AdjustmentAmount (positive)
            adjustedBy,     // AdjustedBy
            "Test adjustment"
        );

        var balance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, null, 100m);
        
        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balance);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        balance.OnHandQuantity.Value.Should().Be(150m); // 100 + 50
    }

    [Fact]
    public async Task HandleAsync_WhenBalanceExistsAndNegative_ShouldDeductQuantity()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var adjustedBy = Guid.NewGuid();
        
        var command = new AdjustStockCommand(
            itemId,
            warehouseId,
            null,
            -30m,           // AdjustmentAmount (negative)
            adjustedBy,
            "Test deduction"
        );

        var balance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, null, 100m);
        
        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balance);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        balance.OnHandQuantity.Value.Should().Be(70m); // 100 - 30
    }

    [Fact]
    public async Task HandleAsync_WhenBalanceNotFoundAndPositive_ShouldCreateNew()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var adjustedBy = Guid.NewGuid();
        
        var command = new AdjustStockCommand(
            itemId,
            warehouseId,
            null,
            50m,
            adjustedBy,
            "New balance"
        );

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockBalance?)null);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _balanceRepoMock.Verify(x => x.AddAsync(It.IsAny<StockBalance>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}


