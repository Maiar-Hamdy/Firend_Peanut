using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Inventory;

public abstract class Document : AggregateRoot
{
    public string DocumentNo { get; private set; } = null!;
    public string DocumentType { get; private set; } = null!;
    public DateOnly DocumentDate { get; private set; }
    public DocumentStatus Status { get; protected set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public Guid? PostedBy { get; private set; }
    public DateTime? PostedAt { get; protected set; }
    public string? Reason { get; private set; }

    protected Document() { }

    protected Document(Guid id, string documentNo, string documentType, DateOnly documentDate, Guid createdBy) : base(id)
    {
        DocumentNo = Guard.AgainstNullOrWhiteSpace(documentNo, nameof(documentNo));
        DocumentType = Guard.AgainstNullOrWhiteSpace(documentType, nameof(documentType));
        DocumentDate = documentDate;
        Status = DocumentStatus.Draft;
        CreatedBy = createdBy;
        CreatedAt = DateTime.UtcNow;
    }

    public void Submit()
    {
        if (Status != DocumentStatus.Draft)
            throw new BusinessRuleViolationException("Document must be in Draft status to submit.");
        Status = DocumentStatus.Submitted;
    }

    public void Approve(Guid approvedBy)
    {
        if (Status != DocumentStatus.Submitted)
            throw new BusinessRuleViolationException("Document must be Submitted to be approved.");
        Status = DocumentStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Post(Guid postedBy)
    {
        if (Status != DocumentStatus.Approved)
            throw new BusinessRuleViolationException("Document must be Approved to be posted.");
        Status = DocumentStatus.Posted;
        PostedBy = postedBy;
        PostedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status != DocumentStatus.Submitted && Status != DocumentStatus.Draft)
            throw new BusinessRuleViolationException("Only Draft or Submitted documents can be rejected.");
        Status = DocumentStatus.Rejected;
        Reason = Guard.AgainstNullOrWhiteSpace(reason, nameof(reason));
    }
}


