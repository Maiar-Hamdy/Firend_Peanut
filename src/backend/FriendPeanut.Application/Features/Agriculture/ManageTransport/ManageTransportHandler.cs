using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Common.ValueObjects;

namespace FriendPeanut.Application.Features.Agriculture.ManageTransport;

public class ManageTransportHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<TransportTrip> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ManageTransportHandler(FriendPeanut.Domain.Abstractions.IRepository<TransportTrip> repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageTransportCommand command, CancellationToken ct)
    {
        try
        {
            var trip = new TransportTrip(
                command.Id, command.TripNo, command.VehicleId, 
                command.TripDate, new Money(command.CostAmount));
                
            if (command.LoadQuantity.HasValue)
                trip.SetLoadQuantity(command.LoadQuantity.Value);

            await _repository.AddAsync(trip, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(command.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}



