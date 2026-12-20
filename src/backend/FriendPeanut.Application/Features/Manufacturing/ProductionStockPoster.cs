using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Repositories;

namespace FriendPeanut.Application.Features.Manufacturing;

/// <summary>
/// MFG-04/05/08: turns the recorded inputs and outputs of a completed internal production
/// order into traceable stock documents (issue for inputs, receipt for outputs) and posts
/// them through the atomic kernel. Losses are recorded on the order only and never become
/// stock (MFG-06). Must run inside the caller's transaction; the kernel joins it.
/// </summary>
public interface IProductionStockPoster
{
    Task PostAsync(ProductionOrder order, Guid postedBy, CancellationToken ct);
}

public sealed class ProductionStockPoster : IProductionStockPoster
{
    private const string ReferenceType = "ProductionOrder";
    private readonly IStockRepository _stockRepository;
    private readonly IAtomicPostingKernel _kernel;

    public ProductionStockPoster(IStockRepository stockRepository, IAtomicPostingKernel kernel)
    {
        _stockRepository = stockRepository ?? throw new ArgumentNullException(nameof(stockRepository));
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
    }

    public async Task PostAsync(ProductionOrder order, Guid postedBy, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Status == DocumentStatus.Posted)
            throw new DomainException("Production order stock effects were already posted.");
        if (order.Inputs.Count == 0 || order.Outputs.Count == 0)
            throw new DomainException("A production order needs at least one input and one output to post stock.");

        var documents = new List<StockDocument>();
        var date = DateOnly.FromDateTime(DateTime.UtcNow);

        // Inputs first so outputs can never be produced from stock that was not consumed.
        foreach (var group in order.Inputs.GroupBy(i => i.WarehouseId))
            documents.Add(Build(order, StockDocumentType.Issue, group.Key, date,
                group.Select(i => (i.ItemId, i.Quantity))));

        foreach (var group in order.Outputs.GroupBy(o => o.WarehouseId))
            documents.Add(Build(order, StockDocumentType.Receipt, group.Key, date,
                group.Select(o => (o.ItemId, o.Quantity))));

        foreach (var document in documents)
            await _stockRepository.AddAsync(document, ct);

        foreach (var document in documents)
            await _kernel.PostDocumentAsync(document.Id, postedBy, ct);
    }

    private static StockDocument Build(
        ProductionOrder order,
        StockDocumentType type,
        Guid warehouseId,
        DateOnly date,
        IEnumerable<(Guid ItemId, decimal Quantity)> lines)
    {
        var document = new StockDocument(Guid.NewGuid(), type, order.Id, ReferenceType, warehouseId, date)
        {
            // System-generated effect of a completed order; the kernel only posts Approved documents.
            Status = DocumentStatus.Approved
        };

        // Same item can appear more than once (re-sorting); keep one line per item.
        foreach (var line in lines.GroupBy(l => l.ItemId))
            document.Lines.Add(new StockDocumentLine(document.Id, line.Key, line.Sum(l => l.Quantity)));

        return document;
    }
}
