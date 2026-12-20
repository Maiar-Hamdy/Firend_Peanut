using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.MasterData.UpdateCostCenter;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class UpdateCostCenterHandlerTests
{
    private readonly Mock<IRepository<CostCenter>> _repo = new();

    [Fact]
    public async Task HandleAsync_WithValidCommand_UpdatesNamesAndPersists()
    {
        var entity = new CostCenter(Guid.NewGuid(), "CC-01", "Old Name", "اسم قديم");
        _repo.Setup(r => r.GetByIdAsync(entity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var result = await new UpdateCostCenterHandler(_repo.Object)
            .HandleAsync(new UpdateCostCenterCommand(entity.Id, "اسم جديد", "New Name"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        entity.Name.Should().Be("New Name");
        entity.NameAr.Should().Be("اسم جديد");
        _repo.Verify(r => r.UpdateAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenMissing_ReturnsFailure()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((CostCenter)null!);

        var result = await new UpdateCostCenterHandler(_repo.Object)
            .HandleAsync(new UpdateCostCenterCommand(Guid.NewGuid(), "اسم", "Name"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }
}
