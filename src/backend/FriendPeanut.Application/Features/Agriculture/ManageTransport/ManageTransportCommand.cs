using System;

namespace FriendPeanut.Application.Features.Agriculture.ManageTransport;

public record ManageTransportCommand(
    Guid Id,
    string TripNo,
    Guid VehicleId,
    DateOnly TripDate,
    decimal? LoadQuantity,
    decimal CostAmount
);
