using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Agriculture;

public class ContractorStatement : AggregateRoot
{
    public Guid ContractorId { get; private set; }
    public decimal TotalWorkValue { get; private set; }
    public decimal TotalPaid { get; private set; }

    private ContractorStatement() { }
    public ContractorStatement(Guid id, Guid contractorId, decimal totalWorkValue, decimal totalPaid) : base(id)
    {
        ContractorId = contractorId; TotalWorkValue = totalWorkValue; TotalPaid = totalPaid;
    }
}
