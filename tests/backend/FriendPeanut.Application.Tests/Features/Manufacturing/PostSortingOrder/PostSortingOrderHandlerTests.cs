using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Manufacturing.PostSortingOrder;

public class PostSortingOrderHandlerTests
{
    private readonly Mock<IRepository<ProductionOrder>> _orderRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly PostSortingOrderHandler _handler;

    public PostSortingOrderHandlerTests()
    {
        _orderRepoMock = new Mock<IRepository<ProductionOrder>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new PostSortingOrderHandler(_orderRepoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenOrderNotFound_ShouldFail()
    {
        _orderRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                      .ReturnsAsync((ProductionOrder?)null);

        var command = new PostSortingOrderCommand(Guid.NewGuid(), Guid.NewGuid());
        var result = await _handler.HandleAsync(command, CancellationToken.None);
        
        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Error);
    }
}





