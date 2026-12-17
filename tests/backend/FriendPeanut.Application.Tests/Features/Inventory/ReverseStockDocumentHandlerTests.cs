using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Features.Inventory.ReverseStockDocument;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.Inventory;

public class ReverseStockDocumentHandlerTests
{
    private readonly Mock<IRepository<StockDocument>> _docRepoMock;
    private readonly Mock<IStockBalanceRepository> _balanceRepoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly ReverseStockDocumentHandler _handler;

    public ReverseStockDocumentHandlerTests()
    {
        _docRepoMock = new Mock<IRepository<StockDocument>>();
        _balanceRepoMock = new Mock<IStockBalanceRepository>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new ReverseStockDocumentHandler(_docRepoMock.Object, _balanceRepoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenDocumentNotFound_ShouldReturnFailure()
    {
        // Arrange
        _docRepoMock.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockDocument?)null);

        var command = new ReverseStockDocumentCommand(Guid.NewGuid(), Guid.NewGuid(), "Test reason");

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("not found");
    }
}
