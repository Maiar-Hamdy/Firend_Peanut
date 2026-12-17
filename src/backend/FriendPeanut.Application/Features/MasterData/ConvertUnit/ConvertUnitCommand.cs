using System;

namespace FriendPeanut.Application.Features.MasterData.ConvertUnit;

public record ConvertUnitCommand(
    decimal SourceQuantity,
    string SourceUnitCode,
    string TargetUnitCode
);

public record ConversionResultDto(
    decimal SourceQuantity,
    string SourceUnitCode,
    decimal TargetQuantity,
    string TargetUnitCode,
    decimal ConversionFactor
);
