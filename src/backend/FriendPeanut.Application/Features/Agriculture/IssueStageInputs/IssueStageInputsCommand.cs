using System;

namespace FriendPeanut.Application.Features.Agriculture.IssueStageInputs;

public record IssueStageInputsCommand(
    Guid StageId,
    Guid ItemId,
    Guid LotId,
    decimal QuantityBase,
    Guid IssuedBy
);
