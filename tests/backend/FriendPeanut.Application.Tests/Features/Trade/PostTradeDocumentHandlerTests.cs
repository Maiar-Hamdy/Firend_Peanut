using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Trade;

public class PostTradeDocumentHandlerTests
{
    private readonly Mock<ITradeDocumentRepository> _repo = new();

    [Fact]
    public async Task HandleAsync_WithApprovedDocumentAndLines_PostsAndSaves()
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-10", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), "EGP", DateTime.UtcNow);
        doc.AddLine(Guid.NewGuid(), 2m, 150m);
        doc.Submit();
        doc.Approve();
        _repo.Setup(r => r.GetByIdAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        await new PostTradeDocumentHandler(_repo.Object).HandleAsync(doc.Id, CancellationToken.None);

        doc.Status.Should().Be(TradeDocumentStatus.Posted);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithEmptyLines_ThrowsDomainException()
    {
        var doc = new TradeDocument(Guid.NewGuid(), "INV-11", TradeDocumentType.SalesInvoice, Guid.NewGuid(), Guid.NewGuid(), "EGP", DateTime.UtcNow);
        _repo.Setup(r => r.GetByIdAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        var act = () => new PostTradeDocumentHandler(_repo.Object).HandleAsync(doc.Id, CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>().WithMessage("*no lines*");
    }
}
