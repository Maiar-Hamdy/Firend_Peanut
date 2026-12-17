using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Inventory.AttachDocument;

public class AttachDocumentHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public AttachDocumentHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(AttachDocumentCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var attachmentId = Guid.NewGuid();
            var storageKey = $"attachments/{command.DocumentId}/{attachmentId}_{command.OriginalName}";
            
            // TODO: Inject IFileStorageService here to actually save command.Content to disk/S3
            // For now, we simulate the DB record creation
            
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



