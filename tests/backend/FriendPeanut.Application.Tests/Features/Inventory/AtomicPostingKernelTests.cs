using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Repositories;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Inventory;

public class AtomicPostingKernelTests
{
    private readonly Mock<IStockRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private AtomicPostingKernel CreateKernel() => new(_repo.Object, _uow.Object);

    [Fact]
    public async Task PostDocumentAsync_T10_HundredInEightyOut_LeavesTwenty()
    {
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var receipt = new StockDocument(Guid.NewGuid(), StockDocumentType.Receipt, Guid.NewGuid(), "Test", warehouseId, DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Approved
        };
        receipt.Lines.Add(new StockDocumentLine(receipt.Id, itemId, 100m));

        StockLedgerEntry? receiptEntry = null;
        _repo.Setup(r => r.GetByIdWithLinesAsync(receipt.Id, It.IsAny<CancellationToken>())).ReturnsAsync(receipt);
        _repo.Setup(r => r.GetBalanceAsync(itemId, warehouseId, "DEFAULT", It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        _repo.Setup(r => r.AddLedgerEntryAsync(It.IsAny<StockLedgerEntry>(), It.IsAny<CancellationToken>()))
            .Callback<StockLedgerEntry, CancellationToken>((e, _) => receiptEntry = e)
            .Returns(Task.CompletedTask);

        await CreateKernel().PostDocumentAsync(receipt.Id, Guid.NewGuid(), CancellationToken.None);
        receiptEntry!.BalanceAfter.Should().Be(100m);

        var issue = new StockDocument(Guid.NewGuid(), StockDocumentType.Issue, Guid.NewGuid(), "Test", warehouseId, DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Approved
        };
        issue.Lines.Add(new StockDocumentLine(issue.Id, itemId, 80m));

        StockLedgerEntry? issueEntry = null;
        _repo.Setup(r => r.GetByIdWithLinesAsync(issue.Id, It.IsAny<CancellationToken>())).ReturnsAsync(issue);
        _repo.Setup(r => r.GetBalanceAsync(itemId, warehouseId, "DEFAULT", It.IsAny<CancellationToken>())).ReturnsAsync(100m);
        _repo.Setup(r => r.AddLedgerEntryAsync(It.IsAny<StockLedgerEntry>(), It.IsAny<CancellationToken>()))
            .Callback<StockLedgerEntry, CancellationToken>((e, _) => issueEntry = e)
            .Returns(Task.CompletedTask);

        await CreateKernel().PostDocumentAsync(issue.Id, Guid.NewGuid(), CancellationToken.None);
        issueEntry!.BalanceAfter.Should().Be(20m);
    }

    [Fact]
    public async Task PostDocumentAsync_MultiLineIssueExceedingBalance_ThrowsAndRollsBack()
    {
        var itemId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var doc = new StockDocument(Guid.NewGuid(), StockDocumentType.Issue, Guid.NewGuid(), "Test", warehouseId, DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Approved
        };
        doc.Lines.Add(new StockDocumentLine(doc.Id, itemId, 60m));
        doc.Lines.Add(new StockDocumentLine(doc.Id, itemId, 50m)); // 110 total > 100 available

        _repo.Setup(r => r.GetByIdWithLinesAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        _repo.Setup(r => r.GetBalanceAsync(itemId, warehouseId, "DEFAULT", It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        var act = () => CreateKernel().PostDocumentAsync(doc.Id, Guid.NewGuid(), CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>();
        _uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PostDocumentAsync_EmptyLines_ThrowsDomainException()
    {
        var doc = new StockDocument(Guid.NewGuid(), StockDocumentType.Receipt, Guid.NewGuid(), "Test", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Approved
        };
        _repo.Setup(r => r.GetByIdWithLinesAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        var act = () => CreateKernel().PostDocumentAsync(doc.Id, Guid.NewGuid(), CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>();
        _uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
