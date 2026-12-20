using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>T-09 (lot isolation) and T-11 (ordered locking) regression tests for the posting kernel.</summary>
public class AtomicPostingKernelLotAndLockTests
{
    private readonly Mock<IStockRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Guid _warehouse = Guid.NewGuid();

    private AtomicPostingKernel Kernel() => new(_repo.Object, _uow.Object);

    private StockDocument Approved(StockDocumentType type, params (Guid Item, decimal Qty, string Lot)[] lines)
    {
        var doc = new StockDocument(Guid.NewGuid(), type, Guid.NewGuid(), "Test", _warehouse, DateOnly.FromDateTime(DateTime.UtcNow))
        {
            Status = DocumentStatus.Approved
        };
        foreach (var (item, qty, lot) in lines)
            doc.Lines.Add(new StockDocumentLine(doc.Id, item, qty, lot));
        _repo.Setup(r => r.GetByIdWithLinesAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        return doc;
    }

    [Fact]
    public async Task T09_issue_from_a_lot_with_no_stock_fails_even_when_another_lot_has_stock()
    {
        var item = Guid.NewGuid();
        _repo.Setup(r => r.GetBalanceAsync(item, _warehouse, "LOT-A", It.IsAny<CancellationToken>())).ReturnsAsync(100m);
        _repo.Setup(r => r.GetBalanceAsync(item, _warehouse, "LOT-B", It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        var issue = Approved(StockDocumentType.Issue, (item, 10m, "LOT-B"));

        var act = () => Kernel().PostDocumentAsync(issue.Id, Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        issue.Status.Should().Be(DocumentStatus.Approved);
    }

    [Fact]
    public async Task T09_ledger_entries_carry_the_line_lot()
    {
        var item = Guid.NewGuid();
        StockLedgerEntry? captured = null;
        _repo.Setup(r => r.AddLedgerEntryAsync(It.IsAny<StockLedgerEntry>(), It.IsAny<CancellationToken>()))
            .Callback<StockLedgerEntry, CancellationToken>((e, _) => captured = e).Returns(Task.CompletedTask);
        var receipt = Approved(StockDocumentType.Receipt, (item, 7m, "LOT-9"));

        await Kernel().PostDocumentAsync(receipt.Id, Guid.NewGuid(), CancellationToken.None);

        captured!.LotNumber.Should().Be("LOT-9");
    }

    [Fact]
    public void Line_without_lot_uses_default_lot()
    {
        new StockDocumentLine(Guid.NewGuid(), Guid.NewGuid(), 1m).LotNumber.Should().Be("DEFAULT");
        new StockDocumentLine(Guid.NewGuid(), Guid.NewGuid(), 1m, "  ").LotNumber.Should().Be("DEFAULT");
    }

    [Fact]
    public async Task T11_locks_distinct_keys_once_in_canonical_order_before_reading_balances()
    {
        var low = new Guid("00000000-0000-0000-0000-000000000001");
        var high = new Guid("00000000-0000-0000-0000-000000000002");
        IReadOnlyList<(Guid ItemId, Guid WarehouseId, string LotNumber)>? locked = null;
        var sequence = new List<string>();
        _repo.Setup(r => r.LockStockKeysAsync(It.IsAny<IReadOnlyList<(Guid, Guid, string)>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<(Guid ItemId, Guid WarehouseId, string LotNumber)>, CancellationToken>((k, _) => { locked = k; sequence.Add("lock"); })
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.GetBalanceAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => sequence.Add("read")).ReturnsAsync(0m);
        var receipt = Approved(StockDocumentType.Receipt, (high, 1m, "DEFAULT"), (low, 1m, "DEFAULT"), (high, 2m, "DEFAULT"));

        await Kernel().PostDocumentAsync(receipt.Id, Guid.NewGuid(), CancellationToken.None);

        locked!.Select(k => k.ItemId).Should().Equal(low, high);
        sequence.First().Should().Be("lock");
    }

    [Fact]
    public async Task Reversal_also_takes_the_ordered_locks()
    {
        var item = Guid.NewGuid();
        var posted = Approved(StockDocumentType.Receipt, (item, 5m, "DEFAULT"));
        posted.Status = DocumentStatus.Posted;

        await Kernel().ReverseDocumentAsync(posted.Id, Guid.NewGuid(), "correction", CancellationToken.None);

        _repo.Verify(r => r.LockStockKeysAsync(It.IsAny<IReadOnlyList<(Guid, Guid, string)>>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
