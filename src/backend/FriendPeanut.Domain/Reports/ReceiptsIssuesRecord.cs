using System;

namespace FriendPeanut.Domain.Reports;

public record ReceiptsIssuesRecord(
    DateTime MovementDate,
    string DocumentNo,
    string DocumentType,
    string ItemCode,
    string ItemName,
    string WarehouseName,
    decimal ReceiptQuantity,
    decimal IssueQuantity,
    decimal RunningBalance,
    string LotNo
);
