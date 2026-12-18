using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalStages;

public class ManageAgriculturalStagesHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<AgriStage> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ManageAgriculturalStagesHandler(FriendPeanut.Domain.Abstractions.IRepository<AgriStage> repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageAgriculturalStagesCommand command, CancellationToken ct)
    {
        try
        {
            var stage = new AgriStage(command.Id, command.WorkUnitId, command.NameAr, command.SequenceNo);
            stage.SetDates(command.StartsOn, command.EndsOn);
            await _repository.AddAsync(stage, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(command.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}



