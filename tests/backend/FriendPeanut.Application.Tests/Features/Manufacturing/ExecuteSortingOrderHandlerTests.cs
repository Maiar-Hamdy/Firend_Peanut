using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.Manufacturing;

public class ExecuteSortingOrderHandlerTests
{
    private readonly Mock<IRepository<ProductionOrder>> _orderRepoMock;
    private readonly Mock<IStockBalanceRepository> _balanceRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly ExecuteSortingOrderHandler _handler;

    public ExecuteSortingOrderHandlerTests()
    {
        _orderRepoMock = new Mock<IRepository<ProductionOrder>>();
        _balanceRepoMock = new Mock<IStockBalanceRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new ExecuteSortingOrderHandler(_orderRepoMock.Object, _balanceRepoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenOrderNotFound_ShouldReturnFailure()
    {
        // Arrange
        _orderRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProductionOrder?)null);

        var command = new ExecuteSortingOrderCommand(
            Guid.NewGuid(),
            new List<SortingInputLine>(),
            new List<SortingOutputLine>(),
            new List<SortingLossLine>(),
            Guid.NewGuid(),
            Guid.NewGuid());

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task HandleAsync_WithValidCommand_ShouldDeductInputsAndAddOutputs()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var lotId = Guid.NewGuid();
        var executedBy = Guid.NewGuid();
        var factoryId = Guid.NewGuid();
        
        // FIXED: ProductionOrder constructor requires 6 parameters:
        // (Guid id, string documentNo, DateOnly productionDate, Guid factoryId, Guid responsibleUserId, Guid createdBy)
        var order = new ProductionOrder(
            orderId, 
            "ORD-001", 
            DateOnly.FromDateTime(DateTime.UtcNow),
            factoryId,
            executedBy,
            executedBy);  // createdBy
        
        _orderRepoMock.Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var balance = new StockBalance(Guid.NewGuid(), itemId, warehouseId, lotId, 100m);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(itemId, warehouseId, lotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(balance);

        var command = new ExecuteSortingOrderCommand(
            orderId,
            new List<SortingInputLine> { new SortingInputLine(itemId, lotId, 50m) },
            new List<SortingOutputLine> { new SortingOutputLine(itemId, lotId, 45m, "FINAL") },
            new List<SortingLossLine> { new SortingLossLine(itemId, lotId, 5m, "Normal loss") },
            executedBy,
            warehouseId);

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        balance.OnHandQuantity.Value.Should().Be(95m); // 100 - 50 (input) + 45 (output)
    }
}
