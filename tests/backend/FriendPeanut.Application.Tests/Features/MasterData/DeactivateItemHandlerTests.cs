using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.MasterData.DeactivateItem;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class DeactivateItemHandlerTests
{
    private readonly Mock<IRepository<Item>> _itemRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();

    private DeactivateItemHandler CreateHandler() => new(_itemRepoMock.Object, _uowMock.Object);

    [Fact]
    public async Task HandleAsync_WhenItemNotFound_ShouldReturnFailure()
    {
        _itemRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item)null!);

        var result = await CreateHandler().HandleAsync(
            new DeactivateItemCommand(Guid.NewGuid(), Guid.NewGuid(), "Test"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }

    [Fact]
    public async Task HandleAsync_WhenItemAlreadyInactive_ShouldReturnFailure()
    {
        var item = new Item(Guid.NewGuid(), "Name", "CODE", Guid.NewGuid());
        item.Deactivate("Already deactivated", Guid.NewGuid().ToString());
        _itemRepoMock.Setup(x => x.GetByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var result = await CreateHandler().HandleAsync(
            new DeactivateItemCommand(item.Id, Guid.NewGuid(), "Test"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("already deactivated");
    }

    [Fact]
    public async Task HandleAsync_WhenActiveItem_ShouldDeactivateAndSave()
    {
        var item = new Item(Guid.NewGuid(), "Name", "CODE", Guid.NewGuid());
        _itemRepoMock.Setup(x => x.GetByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var result = await CreateHandler().HandleAsync(
            new DeactivateItemCommand(item.Id, Guid.NewGuid(), "Obsolete item"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.IsActive.Should().BeFalse();
        _itemRepoMock.Verify(x => x.UpdateAsync(item, It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
