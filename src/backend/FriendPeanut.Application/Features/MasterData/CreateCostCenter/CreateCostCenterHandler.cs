using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.CreateCostCenter;

public record CreateCostCenterCommand(string Code, string Name, string? Description);

public class CreateCostCenterValidator : AbstractValidator<CreateCostCenterCommand>
{
    public CreateCostCenterValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class CreateCostCenterHandler : ICommandHandler<CreateCostCenterCommand, Result<Guid>>
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<CostCenter> _repo;

    public CreateCostCenterHandler(FriendPeanut.Domain.Abstractions.IRepository<CostCenter> repo) => _repo = repo;

    public async Task<Result<Guid>> HandleAsync(CreateCostCenterCommand command, CancellationToken cancellationToken)
    {
        var costCenter = new CostCenter 
        { 
            Code = command.Code, 
            Name = command.Name, 
            Description = command.Description ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };
        
        await _repo.AddAsync(costCenter, cancellationToken);
        return Result<Guid>.Success(costCenter.Id);
    }
}


