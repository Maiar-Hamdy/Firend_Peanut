namespace FriendPeanut.Domain.Inventory;

/// <summary>
/// Represents the lifecycle status of a document in the system.
/// This enum covers all document types including stock documents, production orders,
/// purchase documents, and sales documents.
/// </summary>
public enum DocumentStatus
{
    /// <summary>
    /// Document is in draft state and can be edited.
    /// </summary>
    Draft = 0,

    /// <summary>
    /// Document is in progress (e.g., production order being executed).
    /// </summary>
    InProgress = 1,

    /// <summary>
    /// Document has been submitted for approval.
    /// </summary>
    Submitted = 2,

    /// <summary>
    /// Document has been approved by authorized personnel.
    /// </summary>
    Approved = 3,

    /// <summary>
    /// Document has been completed and is ready for posting.
    /// </summary>
    Completed = 4,

    /// <summary>
    /// Document has been posted and stock/financial effects have been applied.
    /// </summary>
    Posted = 5,

    /// <summary>
    /// Document has been rejected during the approval process.
    /// </summary>
    Rejected = 6,

    /// <summary>
    /// Document has been cancelled and will not be processed.
    /// </summary>
    Cancelled = 7
}
