using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.ManageSeasons;

public class ManageSeasonsHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<AgriSeason> _seasonRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ManageSeasonsHandler(FriendPeanut.Domain.Abstractions.IRepository<AgriSeason> seasonRepository, IUnitOfWork unitOfWork)
    {
        _seasonRepository = seasonRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageSeasonsCommand command, CancellationToken ct)
    {
        try
        {
            if (command.Action == "Create")
            {
                var season = new AgriSeason(command.Id, command.Code, command.NameAr, command.StartsOn);
                if (command.EndsOn.HasValue) season.SetEndDate(command.EndsOn.Value);
                await _seasonRepository.AddAsync(season, ct);
            }
            else
            {
                var season = await _seasonRepository.GetByIdAsync(command.Id, ct) 
                    ?? throw new DomainException("Season not found.");
                
                if (command.Action == "Update") { /* Update logic */ }
                else if (command.Action == "Activate") season.Activate();
                else if (command.Action == "Close") season.Close();
                
                await _seasonRepository.UpdateAsync(season, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(command.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}










