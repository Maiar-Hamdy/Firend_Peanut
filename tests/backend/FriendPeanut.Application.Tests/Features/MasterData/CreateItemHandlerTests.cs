using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.MasterData.CreateItem;
using FriendPeanut.Domain.MasterData;
using Moq;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Features.MasterData;

public class CreateItemHandlerTests
{
    private readonly Mock<IRepository<Item>> _repoMock;
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly CreateItemHandler _handler;

    public CreateItemHandlerTests()
    {
        _repoMock = new Mock<IRepository<Item>>();
        _uowMock = new Mock<IUnitOfWork>();
        _handler = new CreateItemHandler(_repoMock.Object, _uowMock.Object);
    }

    [Fact]
    public async Task HandleAsync_WithValidCommand_ShouldCreateItemAndReturnId()
    {
        // Arrange
        var command = new CreateItemCommand(
            "TEST-001", 
            "صنف تجريبي", 
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            1.0m,
            true);

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        _repoMock.Verify(x => x.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenRepositoryThrows_ShouldRollbackTransaction()
    {
        // Arrange
        var command = new CreateItemCommand("TEST-002", "صنف فاشل", Guid.NewGuid(), Guid.NewGuid(), 1.0m, true);

        _uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repoMock.Setup(x => x.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FriendPeanut.Domain.Common.Exceptions.DomainException("Duplicate code"));
        _uowMock.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Act
        var result = await _handler.HandleAsync(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Duplicate code");
        _uowMock.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
