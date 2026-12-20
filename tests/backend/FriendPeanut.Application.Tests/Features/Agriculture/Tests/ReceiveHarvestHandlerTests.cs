using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Agriculture.Tests;

public class ReceiveHarvestHandlerTests
{
    private readonly Mock<IRepository<StockDocument>> _docRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();

    private ReceiveHarvestHandler CreateHandler() => new(_docRepoMock.Object, _uowMock.Object);

    [Fact]
    public async Task HandleAsync_WithValidCommand_CreatesSingleReceiptDocumentWithOneLine()
    {
        StockDocument? savedDoc = null;
        _docRepoMock.Setup(r => r.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()))
            .Callback<StockDocument, CancellationToken>((doc, _) => savedDoc = doc)
            .Returns(Task.CompletedTask);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var cmd = new ReceiveHarvestCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            50m,
            Guid.NewGuid(),
            Guid.NewGuid(),
            125.5m,
            Guid.NewGuid(),
            "tester");

        var result = await CreateHandler().HandleAsync(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        savedDoc.Should().NotBeNull();
        savedDoc!.DocumentType.Should().Be(StockDocumentType.Receipt);
        savedDoc.WarehouseId.Should().Be(cmd.WarehouseId);
        savedDoc.Lines.Should().HaveCount(1);
        _docRepoMock.Verify(r => r.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithZeroQuantity_ReturnsFailure()
    {
        var cmd = new ReceiveHarvestCommand(
            Guid.NewGuid(), Guid.NewGuid(), 0m, Guid.NewGuid(), Guid.NewGuid(), 0m, Guid.NewGuid(), "tester");

        var result = await CreateHandler().HandleAsync(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _docRepoMock.Verify(r => r.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
