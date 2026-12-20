using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;
using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Finance;

public class AccountingTemplate : AggregateRoot
{
    public string TemplateCode { get; private set; } = null!;
    public string SourceOperationType { get; private set; } = null!;
    public bool IsApproved { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public List<AccountingTemplateLine> Lines { get; private set; } = new();

    private AccountingTemplate() { }

    public AccountingTemplate(Guid id, string templateCode, string sourceOperationType) : base(id)
    {
        TemplateCode = Guard.AgainstNullOrWhiteSpace(templateCode, nameof(templateCode));
        SourceOperationType = Guard.AgainstNullOrWhiteSpace(sourceOperationType, nameof(sourceOperationType));
        IsApproved = false;
    }

    public void AddLine(string lineKey, Guid accountId, string debitOrCredit)
    {
        if (debitOrCredit != "Debit" && debitOrCredit != "Credit")
            throw new DomainException("Line must be either Debit or Credit.");
        Lines.Add(new AccountingTemplateLine(Guid.NewGuid(), Id, lineKey, accountId, debitOrCredit));
    }

    public void Approve(string approvedBy)
    {
        IsApproved = true;
        ApprovedBy = Guard.AgainstNullOrWhiteSpace(approvedBy, nameof(approvedBy));
        ApprovedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// FIN-09 gate: refuses execution of unapproved accounting templates until officially signed off.
    /// </summary>
    public void EnsureApproved()
    {
        if (!IsApproved)
        {
            throw new PolicyPendingException(
                "FIN-09",
                $"Accounting template '{TemplateCode}' for '{SourceOperationType}' has not been approved.");
        }
    }
}

public class AccountingTemplateLine : Entity
{
    public Guid TemplateId { get; private set; }
    public string LineKey { get; private set; } = null!;
    public Guid AccountId { get; private set; }
    public string DebitOrCredit { get; private set; } = null!;

    private AccountingTemplateLine() { }

    public AccountingTemplateLine(Guid id, Guid templateId, string lineKey, Guid accountId, string debitOrCredit) : base(id)
    {
        TemplateId = templateId;
        LineKey = Guard.AgainstNullOrWhiteSpace(lineKey, nameof(lineKey));
        AccountId = accountId;
        DebitOrCredit = debitOrCredit;
    }
}
