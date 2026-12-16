using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Agriculture.Tests;

public class ReceiveHarvestHandlerTests
{
    private readonly Mock<IRepository<HarvestReceipt>> _receiptRepoMock;
    private readonly Mock<IStockBalanceRepository> _stockBalanceRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ReceiveHarvestHandler _handler;

    public ReceiveHarvestHandlerTests()
    {
        _receiptRepoMock = new Mock<IRepository<HarvestReceipt>>();
        _stockBalanceRepoMock = new Mock<IStockBalanceRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new ReceiveHarvestHandler(_receiptRepoMock.Object, _stockBalanceRepoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldCreateReceiptAndUpdateBalance()
    {
        // Arrange
        var command = new ReceiveHarvestCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100.5m, Guid.NewGuid(), Guid.NewGuid());
        _stockBalanceRepoMock.Setup(x => x.GetByItemWarehouseLotAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                             .ReturnsAsync((StockBalance)null); // Simulate new balance creation

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        _receiptRepoMock.Verify(x => x.AddAsync(It.IsAny<HarvestReceipt>(), It.IsAny<CancellationToken>()), Times.Once);
        _stockBalanceRepoMock.Verify(x => x.AddAsync(It.IsAny<StockBalance>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
