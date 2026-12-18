using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.ManageEquipment;

public class ManageEquipmentHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Equipment> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ManageEquipmentHandler(FriendPeanut.Domain.Abstractions.IRepository<Equipment> repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageEquipmentCommand command, CancellationToken ct)
    {
        try
        {
            var equipment = new Equipment(command.Id, command.Code, command.NameAr);
            await _repository.AddAsync(equipment, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(command.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}



