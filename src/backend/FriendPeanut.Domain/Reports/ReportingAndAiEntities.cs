using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Reports
{
    // REP-07: Async export jobs
    public class ExportJob : AggregateRoot
    {
        public Guid OwnerUserId { get; private set; }
        public string ReportType { get; private set; } = null!;
        public string Status { get; private set; } = "Pending";
        public string? FileUrl { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? ExpiresAtUtc { get; private set; }

        private ExportJob() { }

        public ExportJob(Guid id, Guid ownerUserId, string reportType) : base(id)
        {
            OwnerUserId = ownerUserId;
            ReportType = Guard.AgainstNullOrWhiteSpace(reportType, nameof(reportType));
            CreatedAtUtc = DateTime.UtcNow;
            ExpiresAtUtc = CreatedAtUtc.AddHours(24);
        }

        public void MarkCompleted(string fileUrl)
        {
            Status = "Completed";
            FileUrl = fileUrl;
        }
    }
}

namespace FriendPeanut.Domain.Ai
{
    // AI-04: User conversations with privacy scoping
    public class AiConversation : AggregateRoot
    {
        public Guid OwnerUserId { get; private set; }
        public List<AiMessage> Messages { get; private set; } = new();

        private AiConversation() { }

        public AiConversation(Guid id, Guid ownerUserId) : base(id)
        {
            OwnerUserId = ownerUserId;
        }

        public void AddUserMessage(string content)
        {
            Messages.Add(new AiMessage(Guid.NewGuid(), "User", content, DateTime.UtcNow));
        }

        public void AddAssistantMessage(string content, string? toolSourceReference)
        {
            Messages.Add(new AiMessage(Guid.NewGuid(), "Assistant", content, DateTime.UtcNow, toolSourceReference));
        }

        public void EnsureOwner(Guid requestingUserId)
        {
            if (OwnerUserId != requestingUserId) 
                throw new DomainException("Access denied: Conversation belongs to another user.");
        }
    }

    public class AiMessage : Entity
    {
        public string Role { get; private set; } = null!;
        public string Content { get; private set; } = null!;
        public DateTime SentAtUtc { get; private set; }
        public string? ToolSourceReference { get; private set; }

        private AiMessage() { }

        public AiMessage(Guid id, string role, string content, DateTime sentAtUtc, string? toolSourceReference = null) : base(id)
        {
            Role = role;
            Content = content;
            SentAtUtc = sentAtUtc;
            ToolSourceReference = toolSourceReference;
        }
    }
}
