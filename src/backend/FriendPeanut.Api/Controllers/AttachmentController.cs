using FriendPeanut.Application.Authorization;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// INV-20: Document Attachments API
    /// Stores file content in local storage + metadata in DB
    /// </summary>
    [ApiController]
    [Route("api/v1/documents/{documentId}/attachments")]
    [Authorize(Policy = PermissionCatalog.StockView)]
    public class AttachmentController : ControllerBase
    {
        private readonly IAttachmentService _attachmentService;
        private readonly FriendPeanutDbContext _context;

        public AttachmentController(IAttachmentService attachmentService, FriendPeanutDbContext context)
        {
            _attachmentService = attachmentService;
            _context = context;
        }

        /// <summary>
        /// Upload a new attachment for a document
        /// </summary>
        [HttpPost]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Upload(
            Guid documentId,
            IFormFile file,
            CancellationToken ct)
        {
            if (file == null || file.Length == 0)
                throw new DomainException("INV-20: الملف فارغ");

            // Save file content via AttachmentService
            using var stream = file.OpenReadStream();
            var storageKey = await _attachmentService.UploadAsync(
                documentId,
                file.FileName,
                stream,
                ct);

            // Save metadata to DB
            var metadata = new AttachmentMetadata
            {
                DocumentId = documentId,
                FileName = file.FileName,
                ContentType = file.ContentType ?? "application/octet-stream",
                FileSizeBytes = file.Length,
                StorageKey = storageKey,
                UploadedBy = User?.Identity?.Name ?? "system",
                UploadedAtUtc = DateTime.UtcNow,
                IsDeleted = false
            };

            await _context.Set<AttachmentMetadata>().AddAsync(metadata, ct);
            await _context.SaveChangesAsync(ct);

            return Created("", new
            {
                metadata.Id,
                metadata.FileName,
                metadata.FileSizeBytes,
                metadata.ContentType,
                metadata.StorageKey,
                metadata.UploadedAtUtc
            });
        }

        /// <summary>
        /// List all attachments for a document
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> List(Guid documentId, CancellationToken ct)
        {
            var attachments = await _context.Set<AttachmentMetadata>()
                .Where(a => a.DocumentId == documentId && !a.IsDeleted)
                .OrderByDescending(a => a.UploadedAtUtc)
                .Select(a => new
                {
                    a.Id,
                    a.FileName,
                    a.ContentType,
                    a.FileSizeBytes,
                    a.UploadedBy,
                    a.UploadedAtUtc
                })
                .ToListAsync(ct);

            return Ok(attachments);
        }

        /// <summary>
        /// Download a specific attachment
        /// </summary>
        [HttpGet("{attachmentId}")]
        public async Task<IActionResult> Download(
            Guid documentId,
            Guid attachmentId,
            CancellationToken ct)
        {
            var metadata = await _context.Set<AttachmentMetadata>()
                .FirstOrDefaultAsync(
                    a => a.Id == attachmentId &&
                         a.DocumentId == documentId &&
                         !a.IsDeleted,
                    ct);

            if (metadata == null)
                return NotFound();

            var stream = await _attachmentService.DownloadAsync(metadata.StorageKey, ct);
            return File(stream, metadata.ContentType, metadata.FileName);
        }

        /// <summary>
        /// Soft delete an attachment (marks as deleted, removes file from storage)
        /// </summary>
        [HttpDelete("{attachmentId}")]
        public async Task<IActionResult> Delete(
            Guid documentId,
            Guid attachmentId,
            CancellationToken ct)
        {
            var metadata = await _context.Set<AttachmentMetadata>()
                .FirstOrDefaultAsync(
                    a => a.Id == attachmentId &&
                         a.DocumentId == documentId,
                    ct);

            if (metadata == null)
                return NotFound();

            // Soft delete - mark as deleted in DB
            metadata.IsDeleted = true;

            // Delete file from storage
            await _attachmentService.DeleteAsync(metadata.StorageKey, ct);

            await _context.SaveChangesAsync(ct);

            return NoContent();
        }
    }
}
