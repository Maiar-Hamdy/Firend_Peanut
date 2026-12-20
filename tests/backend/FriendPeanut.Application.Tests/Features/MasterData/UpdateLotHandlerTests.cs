using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.MasterData.UpdateLot;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class UpdateLotHandlerTests
{
    private readonly Mock<IRepository<Lot>> _repo = new();

    [Fact]
    public async Task HandleAsync_WithValidCommand_UpdatesLotAndPersists()
    {
        var lot = new Lot(Guid.NewGuid()) { LotNumber = "OLD-1", ItemId = Guid.NewGuid(), Status = LotStatus.Active };
        _repo.Setup(r => r.GetByIdAsync(lot.Id, It.IsAny<CancellationToken>())).ReturnsAsync(lot);

        var result = await new UpdateLotHandler(_repo.Object)
            .HandleAsync(new UpdateLotCommand(lot.Id, "NEW-2", "Harvested lot"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        lot.LotNumber.Should().Be("NEW-2");
        lot.Description.Should().Be("Harvested lot");
        _repo.Verify(r => r.UpdateAsync(lot, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithBlankLotNumber_ReturnsFailure()
    {
        var result = await new UpdateLotHandler(_repo.Object)
            .HandleAsync(new UpdateLotCommand(Guid.NewGuid(), "   ", "desc"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }
}
