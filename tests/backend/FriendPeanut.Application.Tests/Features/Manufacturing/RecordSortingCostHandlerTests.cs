using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Manufacturing.RecordSortingCost;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Manufacturing;

public class RecordSortingCostHandlerTests
{
    private readonly Mock<IRepository<ProductionOrder>> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    [Fact]
    public async Task HandleAsync_WithValidCost_AddsCostAndCommits()
    {
        var po = new ProductionOrder(Guid.NewGuid(), "PO-100", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));
        _repo.Setup(r => r.GetByIdAsync(po.Id, It.IsAny<CancellationToken>())).ReturnsAsync(po);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await new RecordSortingCostHandler(_repo.Object, _uow.Object)
            .HandleAsync(new RecordSortingCostCommand(po.Id, 250m, "Sorting labor"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        po.Costs.Should().HaveCount(1);
        _uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithZeroCost_ReturnsFailure()
    {
        var result = await new RecordSortingCostHandler(_repo.Object, _uow.Object)
            .HandleAsync(new RecordSortingCostCommand(Guid.NewGuid(), 0m, "Sorting labor"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }
}
