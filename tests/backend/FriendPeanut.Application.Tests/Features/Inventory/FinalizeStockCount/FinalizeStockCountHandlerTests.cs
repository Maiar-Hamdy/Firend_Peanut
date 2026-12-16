using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Inventory.FinalizeStockCount;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory.FinalizeStockCount;

public class FinalizeStockCountHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly FinalizeStockCountHandler _handler;

    public FinalizeStockCountHandlerTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new FinalizeStockCountHandler(_unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithAdjustment_ShouldReturnAdjustmentDocId()
    {
        var command = new FinalizeStockCountCommand(Guid.NewGuid(), Guid.NewGuid(), true);
        var result = await _handler.HandleAsync(command, CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
    }

    [Fact]
    public async Task HandleAsync_WithoutAdjustment_ShouldReturnNull()
    {
        var command = new FinalizeStockCountCommand(Guid.NewGuid(), Guid.NewGuid(), false);
        var result = await _handler.HandleAsync(command, CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }
}
