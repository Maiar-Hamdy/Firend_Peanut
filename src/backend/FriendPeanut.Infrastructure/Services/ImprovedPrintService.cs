using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Services
{
    /// <summary>
    /// INV-19: Improved Print Service
    /// Generates structured document content ready for PDF conversion.
    /// In production, replace StringBuilder with QuestPDF for real PDF generation.
    /// </summary>
    public class ImprovedPrintService : IPrintService
    {
        private readonly FriendPeanutDbContext _context;
        private readonly IStockRepository _stockRepo;

        public ImprovedPrintService(FriendPeanutDbContext context, IStockRepository stockRepo)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _stockRepo = stockRepo ?? throw new ArgumentNullException(nameof(stockRepo));
        }

        public async Task<byte[]> GenerateDocumentPdfAsync(
            Guid documentId, 
            string documentType, 
            CancellationToken ct)
        {
            var doc = await _stockRepo.GetByIdWithLinesAsync(documentId, ct);
            if (doc == null)
                throw new NotFoundException($"INV-19: المستند {documentId} غير موجود");

            var sb = new StringBuilder();

            // Header
            sb.AppendLine("═══════════════════════════════════════════════════════════");
            sb.AppendLine("                    FRIEND PEANUT CO.");
            sb.AppendLine($"              {documentType} - Document Print");
            sb.AppendLine("═══════════════════════════════════════════════════════════");
            sb.AppendLine();

            // Document Metadata
            sb.AppendLine($"Document ID:      {doc.Id}");
            sb.AppendLine($"Document No:      {doc.DocumentNo}");
            sb.AppendLine($"Document Date:    {doc.DocumentDate}");
            sb.AppendLine($"Document Type:    {doc.DocumentType}");
            sb.AppendLine($"Status:           {doc.Status}");
            sb.AppendLine($"Warehouse ID:     {doc.WarehouseId}");
            sb.AppendLine($"Reference:        {doc.ReferenceId}");
            sb.AppendLine();

            // Lines Section
            sb.AppendLine("───────────────────────────────────────────────────────────");
            sb.AppendLine("ITEM LINES:");
            sb.AppendLine("───────────────────────────────────────────────────────────");

            var lineNum = 1;
            foreach (var line in doc.Lines)
            {
                sb.AppendLine(
                    $"{lineNum}. Item: {line.ItemId}  |  Qty: {line.Quantity}");
                lineNum++;
            }

            // Totals
            sb.AppendLine();
            sb.AppendLine("───────────────────────────────────────────────────────────");
            sb.AppendLine($"Total Lines: {doc.Lines.Count}");
            sb.AppendLine($"Total Quantity: {doc.Lines.Sum(l => l.Quantity)}");
            sb.AppendLine();
            sb.AppendLine($"Printed at: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine("═══════════════════════════════════════════════════════════");

            return Encoding.UTF8.GetBytes(sb.ToString());
        }
    }
}

