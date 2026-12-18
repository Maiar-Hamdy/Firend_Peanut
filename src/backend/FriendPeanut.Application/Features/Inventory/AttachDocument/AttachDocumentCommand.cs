using System;
using System.IO;

namespace FriendPeanut.Application.Features.Inventory.AttachDocument;

public record AttachDocumentCommand(
    Guid DocumentId,
    string OriginalName,
    string ContentType,
    long ByteCount,
    Stream Content,
    Guid UploadedBy
);
