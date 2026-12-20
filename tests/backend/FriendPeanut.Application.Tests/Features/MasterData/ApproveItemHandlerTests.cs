using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.MasterData.ApproveItem;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class ApproveItemHandlerTests
{
    private readonly Mock<IRepository<Item>> _repo = new();

    [Fact]
    public async Task HandleAsync_WhenItemExists_MarksApprovedAndUpdates()
    {
        var item = new Item(Guid.NewGuid(), "Peanut", "PN-1");
        item.IsApproved.Should().BeFalse();
        _repo.Setup(r => r.GetByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var result = await new ApproveItemHandler(_repo.Object)
            .HandleAsync(new ApproveItemCommand(item.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.IsApproved.Should().BeTrue();
        _repo.Verify(r => r.UpdateAsync(item, It.IsAny<CancellationToken>()), Times.Once);
    }
}
