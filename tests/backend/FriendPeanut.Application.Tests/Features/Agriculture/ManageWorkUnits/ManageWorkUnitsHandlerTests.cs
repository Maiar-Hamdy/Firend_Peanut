using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;
using FriendPeanut.Domain.Agriculture;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Agriculture.ManageWorkUnits;

public class ManageWorkUnitsHandlerTests
{
    private readonly Mock<IRepository<AgriWorkUnit>> _repoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ManageWorkUnitsHandler _handler;

    public ManageWorkUnitsHandlerTests()
    {
        _repoMock = new Mock<IRepository<AgriWorkUnit>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new ManageWorkUnitsHandler(_repoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldSucceed()
    {
        var command = new ManageWorkUnitsCommand(Guid.NewGuid(), Guid.NewGuid(), "WU-001", "وحدة عمل 1", 10.5m, "Create");
        var result = await _handler.HandleAsync(command, CancellationToken.None);
        Assert.True(result.IsSuccess);
        _repoMock.Verify(x => x.AddAsync(It.IsAny<AgriWorkUnit>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task HandleAsync_WithInvalidArea_ShouldFail(decimal invalidArea)
    {
        var command = new ManageWorkUnitsCommand(Guid.NewGuid(), Guid.NewGuid(), "WU-001", "وحدة عمل", invalidArea, "Create");
        await Assert.ThrowsAsync<global::FriendPeanut.Domain.Common.Exceptions.DomainException>(
            () => _handler.HandleAsync(command, CancellationToken.None));
    }
}


