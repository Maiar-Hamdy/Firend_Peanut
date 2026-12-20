using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Inventory.AddStockCountLine;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory;

public class AddStockCountLineHandlerTests
{
    private readonly Mock<IRepository<StockCount>> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    [Fact]
    public async Task HandleAsync_WithValidLine_AddsLineAndCommits()
    {
        var count = new StockCount(Guid.NewGuid()) { WarehouseId = Guid.NewGuid(), Status = StockCountStatus.Draft };
        _repo.Setup(r => r.GetByIdAsync(count.Id, It.IsAny<CancellationToken>())).ReturnsAsync(count);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await new AddStockCountLineHandler(_repo.Object, _uow.Object)
            .HandleAsync(new AddStockCountLineCommand(count.Id, Guid.NewGuid(), 42m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        count.Lines.Should().HaveCount(1);
        count.Status.Should().Be(StockCountStatus.InProgress);
        _uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithNegativeQuantity_ReturnsFailure()
    {
        var result = await new AddStockCountLineHandler(_repo.Object, _uow.Object)
            .HandleAsync(new AddStockCountLineCommand(Guid.NewGuid(), Guid.NewGuid(), -5m), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }
}
