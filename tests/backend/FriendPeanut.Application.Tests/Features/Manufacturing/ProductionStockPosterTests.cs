using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Manufacturing;
using FriendPeanut.Application.Features.Manufacturing.Peeling;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Repositories;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Manufacturing;

public class ProductionStockPosterTests
{
    private readonly Mock<IStockRepository> _stock = new();
    private readonly Mock<IAtomicPostingKernel> _kernel = new();
    private readonly List<StockDocument> _added = new();

    public ProductionStockPosterTests()
    {
        _stock.Setup(r => r.AddAsync(It.IsAny<StockDocument>(), It.IsAny<CancellationToken>()))
            .Callback<StockDocument, CancellationToken>((d, _) => _added.Add(d))
            .Returns(Task.CompletedTask);
    }

    private ProductionStockPoster Poster() => new(_stock.Object, _kernel.Object);

    private static ProductionOrder OrderWith(Guid wh, Guid input, Guid output, decimal inQty, decimal outQty)
    {
        var order = new ProductionOrder(Guid.NewGuid(), "PO-1", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));
        order.AddInput(input, wh, null, inQty);
        order.AddOutput(output, wh, null, outQty);
        return order;
    }

    [Fact]
    public async Task Post_creates_issue_for_inputs_and_receipt_for_outputs_and_posts_inputs_first()
    {
        var wh = Guid.NewGuid(); var inp = Guid.NewGuid(); var outp = Guid.NewGuid();
        var order = OrderWith(wh, inp, outp, 100m, 80m);
        var posted = new List<Guid>();
        _kernel.Setup(k => k.PostDocumentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, Guid, CancellationToken>((id, _, _) => posted.Add(id))
            .Returns(Task.CompletedTask);

        await Poster().PostAsync(order, Guid.NewGuid(), CancellationToken.None);

        _added.Should().HaveCount(2);
        _added[0].DocumentType.Should().Be(StockDocumentType.Issue);
        _added[0].Lines.Single().Quantity.Should().Be(100m);
        _added[1].DocumentType.Should().Be(StockDocumentType.Receipt);
        _added[1].Lines.Single().Quantity.Should().Be(80m);
        _added.Should().OnlyContain(d => d.Status == DocumentStatus.Approved && d.ReferenceId == order.Id);
        posted.Should().Equal(_added.Select(d => d.Id));
    }

    [Fact]
    public async Task Post_does_not_turn_losses_into_stock()
    {
        var wh = Guid.NewGuid(); var inp = Guid.NewGuid();
        var order = OrderWith(wh, inp, Guid.NewGuid(), 100m, 70m);
        order.RecordLoss(inp, 30m, "Peeling shell loss");

        await Poster().PostAsync(order, Guid.Empty, CancellationToken.None);

        _added.SelectMany(d => d.Lines).Sum(l => l.Quantity).Should().Be(170m); // 100 issued + 70 received, loss absent
    }

    [Fact]
    public async Task Post_splits_documents_per_warehouse()
    {
        var order = new ProductionOrder(Guid.NewGuid(), "PO-2", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));
        order.AddInput(Guid.NewGuid(), Guid.NewGuid(), null, 10m);
        order.AddOutput(Guid.NewGuid(), Guid.NewGuid(), null, 9m);

        await Poster().PostAsync(order, Guid.Empty, CancellationToken.None);

        _added.Select(d => d.WarehouseId).Distinct().Should().HaveCount(2);
    }

    [Fact]
    public async Task Post_rejects_already_posted_order_without_touching_stock()
    {
        var order = OrderWith(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, 9m);
        order.MarkAsPosted();

        var act = () => Poster().PostAsync(order, Guid.Empty, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _added.Should().BeEmpty();
        _kernel.Verify(k => k.PostDocumentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Peeling_handler_posts_stock_and_marks_order_posted_in_one_transaction()
    {
        var wh = Guid.NewGuid();
        var order = new ProductionOrder(Guid.NewGuid(), "PO-3", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));
        var repo = new Mock<IRepository<ProductionOrder>>();
        repo.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        var uow = new Mock<IUnitOfWork>();
        var poster = new Mock<IProductionStockPoster>();

        var handler = new ExecutePeelingOrderHandler(repo.Object, uow.Object, null, poster.Object);
        var result = await handler.HandleAsync(
            new ExecutePeelingOrderCommand(order.Id, Guid.NewGuid(), Guid.NewGuid(), wh, 100m, 80m, 20m), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(DocumentStatus.Posted);
        poster.Verify(p => p.PostAsync(order, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Peeling_handler_rolls_back_when_posting_fails_for_insufficient_stock()
    {
        var order = new ProductionOrder(Guid.NewGuid(), "PO-4", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow));
        var repo = new Mock<IRepository<ProductionOrder>>();
        repo.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        var uow = new Mock<IUnitOfWork>();
        var poster = new Mock<IProductionStockPoster>();
        poster.Setup(p => p.PostAsync(It.IsAny<ProductionOrder>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FriendPeanut.Domain.Exceptions.DomainException("insufficient stock"));

        var handler = new ExecutePeelingOrderHandler(repo.Object, uow.Object, null, poster.Object);
        var result = await handler.HandleAsync(
            new ExecutePeelingOrderCommand(order.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, 80m, 20m), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("insufficient stock");
        uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Kernel_joins_an_ambient_transaction_instead_of_nesting()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.HasActiveTransaction).Returns(true);
        var repo = new Mock<IStockRepository>();
        var wh = Guid.NewGuid(); var item = Guid.NewGuid();
        var doc = new StockDocument(Guid.NewGuid(), StockDocumentType.Receipt, Guid.NewGuid(), "T", wh, DateOnly.FromDateTime(DateTime.UtcNow))
        { Status = DocumentStatus.Approved };
        doc.Lines.Add(new StockDocumentLine(doc.Id, item, 5m));
        repo.Setup(r => r.GetByIdWithLinesAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        await new AtomicPostingKernel(repo.Object, uow.Object).PostDocumentAsync(doc.Id, Guid.Empty, CancellationToken.None);

        uow.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        doc.Status.Should().Be(DocumentStatus.Posted);
    }
}
