using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory
{
    /// <summary>
    /// INV-20: Attachment Metadata - stored in DB, file content in storage
    /// </summary>
    public class AttachmentMetadata : Entity
    {
        public Guid DocumentId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string StorageKey { get; set; } = string.Empty;
        public string UploadedBy { get; set; } = string.Empty;
        public DateTime UploadedAtUtc { get; set; }
        public bool IsDeleted { get; set; }
    }
}
