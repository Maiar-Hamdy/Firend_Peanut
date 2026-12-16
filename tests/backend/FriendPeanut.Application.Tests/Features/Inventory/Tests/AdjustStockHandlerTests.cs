using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Inventory.AdjustStock;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory.Tests;

public class AdjustStockHandlerTests
{
    private readonly Mock<IStockBalanceRepository> _stockBalanceRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly AdjustStockHandler _handler;

    public AdjustStockHandlerTests()
    {
        _stockBalanceRepoMock = new Mock<IStockBalanceRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AdjustStockHandler(_stockBalanceRepoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenQuantityDeltaIsPositive_ShouldAddQuantityAndSucceed()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var lotId = Guid.NewGuid();
        var command = new AdjustStockCommand(itemId, lotId, warehouseId, 10m, "Found extra", false, Guid.NewGuid());
        
        var existingBalance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, lotId, Guid.Empty);
        _stockBalanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, lotId, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(existingBalance);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        _stockBalanceRepoMock.Verify(x => x.Update(existingBalance), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenNegativeWithoutOverride_ShouldFail()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var lotId = Guid.NewGuid();
        var command = new AdjustStockCommand(itemId, lotId, warehouseId, -50m, "", false, Guid.NewGuid());
        
        var existingBalance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, lotId, Guid.Empty);
        existingBalance.AddQuantity(10m); // Only 10 in stock
        _stockBalanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, lotId, It.IsAny<CancellationToken>()))
                             .ReturnsAsync(existingBalance);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Insufficient stock", result.Error);
        _unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
