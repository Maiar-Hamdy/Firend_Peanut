using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.Agriculture.Tests;

public class ReceiveHarvestHandlerTests
{
    private readonly Mock<IRepository<HarvestReceipt>> _harvestRepoMock;
    private readonly Mock<IRepository<StockDocument>> _docRepoMock;
    private readonly Mock<IStockBalanceRepository> _balanceRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly ReceiveHarvestHandler _handler;

    public ReceiveHarvestHandlerTests()
    {
        _harvestRepoMock = new Mock<IRepository<HarvestReceipt>>();
        _docRepoMock = new Mock<IRepository<StockDocument>>();
        _balanceRepoMock = new Mock<IStockBalanceRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new ReceiveHarvestHandler(
            _harvestRepoMock.Object,
            _docRepoMock.Object,
            _balanceRepoMock.Object,
            _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithValidCommand_ShouldCreateHarvestAndStockDocument()
    {
        // Arrange
        var command = new ReceiveHarvestCommand(
            Guid.NewGuid(),   // SeasonId
            Guid.NewGuid(),   // WorkUnitId
            DateOnly.FromDateTime(DateTime.UtcNow),
            100m,             // QuantityBase
            Guid.NewGuid(),   // LotId
            Guid.NewGuid(),   // ItemId
            Guid.NewGuid(),   // WarehouseId
            Guid.NewGuid()    // ReceivedBy
        );

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockBalance?)null);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        _harvestRepoMock.Verify(x => x.AddAsync(It.IsAny<HarvestReceipt>(), It.IsAny<CancellationToken>()), Times.Once);
        _docRepoMock.Verify(x => x.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenBalanceExists_ShouldAddQuantity()
    {
        // Arrange
        var command = new ReceiveHarvestCommand(
            Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow),
            50m, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var existingBalance = new StockBalance(Guid.NewGuid(), command.ItemId, command.WarehouseId, command.LotId, 100m);
        
        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _balanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(command.ItemId, command.WarehouseId, command.LotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBalance);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        existingBalance.OnHandQuantity.Value.Should().Be(150m); // 100 + 50
    }
}
