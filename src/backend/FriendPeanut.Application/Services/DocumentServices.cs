using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Application.Services
{
    /// <summary>
    /// INV-20: Attachment Service Interface
    /// Clean Architecture: Application Layer uses Stream, not IFormFile
    /// Infrastructure Layer handles ASP.NET Core specifics
    /// </summary>
    public interface IAttachmentService
    {
        Task<string> UploadAsync(Guid documentId, string fileName, Stream content, CancellationToken ct);
        Task<Stream> DownloadAsync(string storageKey, CancellationToken ct);
        Task DeleteAsync(string storageKey, CancellationToken ct);
    }

    /// <summary>
    /// INV-19: Print Service Interface
    /// </summary>
    public interface IPrintService
    {
        Task<byte[]> GenerateDocumentPdfAsync(Guid documentId, string documentType, CancellationToken ct);
    }

    /// <summary>
    /// Basic Print Service - Returns simple text (placeholder for QuestPDF in production)
    /// </summary>
    public class BasicPrintService : IPrintService
    {
        public async Task<byte[]> GenerateDocumentPdfAsync(Guid documentId, string documentType, CancellationToken ct)
        {
            // INV-19: Basic implementation. In production, replace with QuestPDF or similar.
            await Task.CompletedTask;
            var content = $"FRIEND PEANUT - {documentType} Document\nID: {documentId}\nStatus: Printed\nDate: {DateTime.UtcNow}";
            return System.Text.Encoding.UTF8.GetBytes(content);
        }
    }
}
