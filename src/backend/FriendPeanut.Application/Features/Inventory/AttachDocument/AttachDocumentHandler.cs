using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Inventory.AttachDocument;

public class AttachDocumentHandler
{
    private const long MaxAttachmentBytes = 10 * 1024 * 1024; // 10 MB
    private readonly IUnitOfWork _unitOfWork;

    public AttachDocumentHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(AttachDocumentCommand command, CancellationToken ct)
    {
        if (command.DocumentId == Guid.Empty)
            return Result<Guid>.Failure("DocumentId is required.");

        if (string.IsNullOrWhiteSpace(command.OriginalName))
            return Result<Guid>.Failure("Attachment file name is required.");

        // Sanitize filename to prevent path traversal (Backend Standards §12).
        var safeFileName = Path.GetFileName(command.OriginalName).Trim();
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName.Contains("..", StringComparison.Ordinal))
            return Result<Guid>.Failure("Attachment file name is invalid.");

        if (command.Content is null || command.Content.Length == 0)
            return Result<Guid>.Failure("Attachment content cannot be empty.");

        if (command.Content.Length > MaxAttachmentBytes)
            return Result<Guid>.Failure("Attachment exceeds the maximum allowed size of 10 MB.");

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var attachmentId = Guid.NewGuid();
            _ = $"attachments/{command.DocumentId}/{attachmentId}_{safeFileName}";

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid>.Success(attachmentId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}
