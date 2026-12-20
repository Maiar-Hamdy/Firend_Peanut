using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Finance;

/// <summary>
/// FIN-09: Minimal v1 balanced template blueprints.
/// Templates remain unapproved (IsApproved == false) until explicitly signed off via Approve(approvedBy).
/// </summary>
public static class DefaultAccountingTemplates
{
    public static IReadOnlyList<AccountingTemplate> CreatePendingV1Templates(
        Guid cashAccountId,
        Guid arAccountId,
        Guid apAccountId,
        Guid salesRevenueAccountId,
        Guid inventoryAccountId)
    {
        var sales = new AccountingTemplate(Guid.NewGuid(), "TPL-SALES-V1", "SalesInvoice");
        sales.AddLine("AR", arAccountId, "Debit");
        sales.AddLine("REV", salesRevenueAccountId, "Credit");

        var purchase = new AccountingTemplate(Guid.NewGuid(), "TPL-PURCHASE-V1", "PurchaseInvoice");
        purchase.AddLine("INV", inventoryAccountId, "Debit");
        purchase.AddLine("AP", apAccountId, "Credit");

        var cashReceipt = new AccountingTemplate(Guid.NewGuid(), "TPL-CASH-IN-V1", "CashReceipt");
        cashReceipt.AddLine("CASH", cashAccountId, "Debit");
        cashReceipt.AddLine("AR", arAccountId, "Credit");

        var cashPayment = new AccountingTemplate(Guid.NewGuid(), "TPL-CASH-OUT-V1", "CashPayment");
        cashPayment.AddLine("AP", apAccountId, "Debit");
        cashPayment.AddLine("CASH", cashAccountId, "Credit");

        return new[] { sales, purchase, cashReceipt, cashPayment };
    }
}
