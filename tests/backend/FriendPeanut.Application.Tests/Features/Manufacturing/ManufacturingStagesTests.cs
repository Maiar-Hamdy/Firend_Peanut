using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Manufacturing.Cracking;
using FriendPeanut.Application.Features.Manufacturing.ExternalProduction;
using FriendPeanut.Application.Features.Manufacturing.Peeling;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Manufacturing;

public class ManufacturingStagesTests
{
    private readonly Mock<IRepository<ProductionOrder>> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private ProductionOrder NewOrder() =>
        new(Guid.NewGuid(), "PO-STAGE", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));

    [Fact]
    public async Task Peeling_WithValidMassBalance_CompletesOrder()
    {
        var order = NewOrder();
        _repo.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var result = await new ExecutePeelingOrderHandler(_repo.Object, _uow.Object)
            .HandleAsync(new ExecutePeelingOrderCommand(order.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, 75m, 25m, LaborCost: 150m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Inputs.Should().HaveCount(1);
        order.Outputs.Should().HaveCount(1);
        order.Losses.Should().HaveCount(1);
        order.Costs.Should().HaveCount(1);
        order.Status.Should().Be(DocumentStatus.Completed);
    }

    [Fact]
    public async Task Cracking_OutputPlusLossExceedingInput_ReturnsFailure()
    {
        var result = await new ExecuteCrackingOrderHandler(_repo.Object, _uow.Object)
            .HandleAsync(new ExecuteCrackingOrderCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, 80m, 30m), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task ExternalProduction_WithVendorFee_RecordsLossAndCost()
    {
        var order = NewOrder();
        _repo.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var result = await new ExecuteExternalProductionHandler(_repo.Object, _uow.Object)
            .HandleAsync(new ExecuteExternalProductionCommand(order.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 200m, 180m, 20m, 500m, "Delta Roasters"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Losses.Should().HaveCount(1);
        order.Costs.Should().HaveCount(1);
        order.Status.Should().Be(DocumentStatus.Completed);
    }
}
