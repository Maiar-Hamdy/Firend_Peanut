using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Agriculture;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Agriculture.ManageWorkUnits;

public class ManageWorkUnitsHandlerTests
{
    private readonly Mock<IRepository<AgriWorkUnit>> _repoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private ManageWorkUnitsHandler CreateHandler() => new(_repoMock.Object, _unitOfWorkMock.Object);

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldSucceed()
    {
        var command = new ManageWorkUnitsCommand(Guid.NewGuid(), Guid.NewGuid(), "WU-001", "وحدة عمل 1", 10.5m, "Create");

        var result = await CreateHandler().HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repoMock.Verify(x => x.AddAsync(It.IsAny<AgriWorkUnit>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task HandleAsync_WithInvalidArea_ShouldReturnFailure(decimal invalidArea)
    {
        var command = new ManageWorkUnitsCommand(Guid.NewGuid(), Guid.NewGuid(), "WU-001", "وحدة عمل", invalidArea, "Create");

        var result = await CreateHandler().HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _repoMock.Verify(x => x.AddAsync(It.IsAny<AgriWorkUnit>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
