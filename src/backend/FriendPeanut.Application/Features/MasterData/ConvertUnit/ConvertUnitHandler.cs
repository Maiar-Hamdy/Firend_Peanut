using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Services;

namespace FriendPeanut.Application.Features.MasterData.ConvertUnit;

public class ConvertUnitHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Unit> _unitRepo;
    private readonly UnitConversionService _conversionService;

    public ConvertUnitHandler(FriendPeanut.Domain.Abstractions.IRepository<Unit> unitRepo)
    {
        _unitRepo = unitRepo;
        _conversionService = new UnitConversionService();
    }

    public async Task<Result<ConversionResultDto>> HandleAsync(ConvertUnitCommand command, CancellationToken ct)
    {
        try
        {
            var units = await _unitRepo.ListAsync(u => true, ct);
            var sourceUnit = units.FirstOrDefault(u => u.Code == command.SourceUnitCode);
            var targetUnit = units.FirstOrDefault(u => u.Code == command.TargetUnitCode);

            if (sourceUnit == null)
                return Result<ConversionResultDto>.Failure($"Source unit '{command.SourceUnitCode}' not found.");
            if (targetUnit == null)
                return Result<ConversionResultDto>.Failure($"Target unit '{command.TargetUnitCode}' not found.");

            var sourceQty = new Quantity(command.SourceQuantity, sourceUnit.Code);
            var targetQty = _conversionService.Convert(sourceQty, sourceUnit, targetUnit);

            var factor = targetUnit.BaseConversionFactor / sourceUnit.BaseConversionFactor;

            return Result<ConversionResultDto>.Success(new ConversionResultDto(
                command.SourceQuantity,
                command.SourceUnitCode,
                targetQty.Value,
                command.TargetUnitCode,
                factor
            ));
        }
        catch (DomainException ex)
        {
            return Result<ConversionResultDto>.Failure(ex.Message);
        }
    }
}


