using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;

public class ManageWorkUnitsHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<AgriWorkUnit> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ManageWorkUnitsHandler(FriendPeanut.Domain.Abstractions.IRepository<AgriWorkUnit> repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageWorkUnitsCommand command, CancellationToken ct)
    {
        try
        {
            var workUnit = new AgriWorkUnit(command.Id, command.SeasonId, command.Code, command.NameAr, command.AreaFeddan);
            await _repository.AddAsync(workUnit, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(command.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}



