using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Manufacturing.ReconcileSortingOrder;

public class ReconcileSortingOrderHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ReconcileSortingOrderHandler _handler;

    public ReconcileSortingOrderHandlerTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new ReconcileSortingOrderHandler(_unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithBalancedReconciliation_ShouldSucceed()
    {
        var command = new ReconcileSortingOrderCommand(
            Guid.NewGuid(),
            new List<ReconcileLine>
            {
                new ReconcileLine(
                    Guid.NewGuid(), Guid.NewGuid(), 100m,
                    new List<OutputItem>
                    {
                        new OutputItem(Guid.NewGuid(), Guid.NewGuid(), 80m, "FINAL"),
                        new OutputItem(Guid.NewGuid(), Guid.NewGuid(), 15m, "BYPRODUCT")
                    },
                    5m, "Normal loss")
            },
            Guid.NewGuid());

        var result = await _handler.HandleAsync(command, CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task HandleAsync_WithUnbalancedReconciliation_ShouldFail()
    {
        var command = new ReconcileSortingOrderCommand(
            Guid.NewGuid(),
            new List<ReconcileLine>
            {
                new ReconcileLine(
                    Guid.NewGuid(), Guid.NewGuid(), 100m,
                    new List<OutputItem>
                    {
                        new OutputItem(Guid.NewGuid(), Guid.NewGuid(), 80m, "FINAL")
                    },
                    5m, "Loss") // 80 + 5 != 100, mismatch!
            },
            Guid.NewGuid());

        var result = await _handler.HandleAsync(command, CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Contains("mismatch", result.Error);
    }
}
