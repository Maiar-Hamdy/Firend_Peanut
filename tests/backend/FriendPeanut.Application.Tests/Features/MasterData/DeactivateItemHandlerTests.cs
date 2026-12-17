using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.MasterData.DeactivateItem;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class DeactivateItemHandlerTests
{
    private readonly Mock<IRepository<Item>> _itemRepoMock;
    private readonly Mock<IStockBalanceRepository> _balanceRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly DeactivateItemHandler _handler;

    public DeactivateItemHandlerTests()
    {
        _itemRepoMock = new Mock<IRepository<Item>>();
        _balanceRepoMock = new Mock<IStockBalanceRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new DeactivateItemHandler(_itemRepoMock.Object, _balanceRepoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenItemNotFound_ShouldReturnFailure()
    {
        _itemRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item?)null);

        var result = await _handler.HandleAsync(
            new DeactivateItemCommand(Guid.NewGuid(), Guid.NewGuid(), "Test"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task HandleAsync_WhenItemAlreadyInactive_ShouldReturnFailure()
    {
        var item = new Item(Guid.NewGuid(), "CODE", "Name", Guid.NewGuid());
        item.Deactivate(Guid.NewGuid(), "Already deactivated");
        
        _itemRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var result = await _handler.HandleAsync(
            new DeactivateItemCommand(item.Id, Guid.NewGuid(), "Test"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("already deactivated");
    }

    [Fact]
    public async Task HandleAsync_WhenItemHasStockBalance_ShouldReturnFailure()
    {
        var item = new Item(Guid.NewGuid(), "CODE", "Name", Guid.NewGuid());
        _itemRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var balance = new StockBalance(Guid.NewGuid(), item.Id, Guid.NewGuid(), null, 100m);
        _balanceRepoMock.Setup(x => x.GetByItemIdAsync(item.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<StockBalance> { balance });

        var result = await _handler.HandleAsync(
            new DeactivateItemCommand(item.Id, Guid.NewGuid(), "Test"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("stock");
    }
}
