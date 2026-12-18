using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.PurchasesAndSales;

namespace FriendPeanut.Application.Features.Reports.PartyActivity;

public record PartyActivityReportQuery(Guid PartyId, DateOnly FromDate, DateOnly ToDate);

public class PartyActivityReportDto
{
    public string DocumentType { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public DateOnly DocumentDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class PartyActivityReportHandler : IQueryHandler<PartyActivityReportQuery, Result<List<PartyActivityReportDto>>>
{
    private readonly IRepository<PurchaseDocument> _purchaseRepo;
    private readonly IRepository<SalesDocument> _salesRepo;

    public PartyActivityReportHandler(IRepository<PurchaseDocument> purchaseRepo, IRepository<SalesDocument> salesRepo)
    {
        _purchaseRepo = purchaseRepo;
        _salesRepo = salesRepo;
    }

    public async Task<Result<List<PartyActivityReportDto>>> HandleAsync(PartyActivityReportQuery query, CancellationToken cancellationToken)
    {
        var purchases = await _purchaseRepo.GetAllAsync(cancellationToken);
        var sales = await _salesRepo.GetAllAsync(cancellationToken);

        var purchaseDtos = purchases
            .Where(x => x.PartyId == query.PartyId && x.DocumentDate >= query.FromDate && x.DocumentDate <= query.ToDate)
            .Select(x => new PartyActivityReportDto {
                DocumentType = "Purchase",
                DocumentNumber = x.DocumentNumber,
                DocumentDate = x.DocumentDate,
                TotalAmount = x.TotalAmount,
                Status = x.Status
            });

        var salesDtos = sales
            .Where(x => x.PartyId == query.PartyId && x.DocumentDate >= query.FromDate && x.DocumentDate <= query.ToDate)
            .Select(x => new PartyActivityReportDto {
                DocumentType = "Sale",
                DocumentNumber = x.DocumentNumber,
                DocumentDate = x.DocumentDate,
                TotalAmount = x.TotalAmount,
                Status = x.Status
            });

        var combined = purchaseDtos.Concat(salesDtos).OrderBy(x => x.DocumentDate).ToList();
        return Result<List<PartyActivityReportDto>>.Success(combined);
    }
}

