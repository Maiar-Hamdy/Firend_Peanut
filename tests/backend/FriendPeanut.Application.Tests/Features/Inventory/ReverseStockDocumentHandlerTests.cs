using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Inventory.ReverseStockDocument;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory;

public class ReverseStockDocumentHandlerTests
{
    private readonly Mock<IRepository<StockDocument>> _docRepoMock = new();
    private readonly Mock<IAtomicPostingKernel> _kernelMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();

    private ReverseStockDocumentHandler CreateHandler() => new(_docRepoMock.Object, _kernelMock.Object, _uowMock.Object);

    [Fact]
    public async Task HandleAsync_WhenDocumentNotFound_ShouldReturnFailure()
    {
        _docRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockDocument)null!);

        var command = new ReverseStockDocumentCommand(Guid.NewGuid(), Guid.NewGuid(), "Test reason");
        var result = await CreateHandler().HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("INV-13");
    }

    [Fact]
    public async Task HandleAsync_WhenReasonBlank_ShouldReturnFailure()
    {
        var command = new ReverseStockDocumentCommand(Guid.NewGuid(), Guid.NewGuid(), "  ");
        var result = await CreateHandler().HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _kernelMock.Verify(k => k.ReverseDocumentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenDocumentPosted_ShouldReverseViaAtomicKernel()
    {
        var doc = new StockDocument(Guid.NewGuid(), StockDocumentType.Receipt, Guid.NewGuid(), "Test", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Posted
        };
        _docRepoMock.Setup(x => x.GetByIdAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        var userId = Guid.NewGuid();
        var result = await CreateHandler().HandleAsync(new ReverseStockDocumentCommand(doc.Id, userId, "Wrong entry"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _kernelMock.Verify(k => k.ReverseDocumentAsync(doc.Id, userId, "Wrong entry", It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
