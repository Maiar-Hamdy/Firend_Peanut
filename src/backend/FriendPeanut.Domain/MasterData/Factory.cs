using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Factory : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;

    private Factory() { }

    public Factory(Guid id, string code, string nameAr) : base(id)
    {
        if (code != "F1_SORTING" && code != "F2_PEELING")
            throw new Common.Exceptions.DomainException("Factory code must be F1_SORTING or F2_PEELING.");
        Code = code;
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
    }
}
