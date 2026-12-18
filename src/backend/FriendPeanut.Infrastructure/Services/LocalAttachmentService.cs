using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Infrastructure.Services
{
    /// <summary>
    /// INV-20: Local File System Attachment Service
    /// Infrastructure Layer handles file system operations
    /// </summary>
    public class LocalAttachmentService : IAttachmentService
    {
        private readonly string _basePath;

        public LocalAttachmentService()
        {
            _basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Attachments");
            if (!Directory.Exists(_basePath))
            {
                Directory.CreateDirectory(_basePath);
            }
        }

        public async Task<string> UploadAsync(Guid documentId, string fileName, Stream content, CancellationToken ct)
        {
            if (content == null) throw new DomainException("INV-20: محتوى الملف فارغ");
            if (string.IsNullOrWhiteSpace(fileName)) throw new DomainException("INV-20: اسم الملف مطلوب");

            var ext = Path.GetExtension(fileName);
            var storageKey = $"doc_{documentId}_{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(_basePath, storageKey);

            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await content.CopyToAsync(fileStream, ct);
            }

            return storageKey;
        }

        public async Task<Stream> DownloadAsync(string storageKey, CancellationToken ct)
        {
            var fullPath = Path.Combine(_basePath, storageKey);
            if (!File.Exists(fullPath)) throw new NotFoundException("INV-20: المرفق غير موجود");

            var memoryStream = new MemoryStream();
            using (var fileStream = new FileStream(fullPath, FileMode.Open))
            {
                await fileStream.CopyToAsync(memoryStream, ct);
            }
            memoryStream.Position = 0;
            return memoryStream;
        }

        public Task DeleteAsync(string storageKey, CancellationToken ct)
        {
            var fullPath = Path.Combine(_basePath, storageKey);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return Task.CompletedTask;
        }
    }
}
