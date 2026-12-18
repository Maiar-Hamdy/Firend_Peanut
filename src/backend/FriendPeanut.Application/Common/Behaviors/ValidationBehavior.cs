using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Common.Behaviors;

/// <summary>
/// Generic validation behavior that automatically validates commands/queries 
/// before they reach handlers using FluentValidation.
/// </summary>
public class ValidationBehavior<TRequest>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<Result<T>> ValidateAndExecuteAsync<T>(
        TRequest request, 
        System.Func<CancellationToken, Task<Result<T>>> next,
        CancellationToken ct)
    {
        if (!_validators.Any()) return await next(ct);

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, ct)));
        var failures = validationResults.SelectMany(r => r.Errors).Where(f => f != null).ToList();

        if (failures.Count != 0)
        {
            var errors = string.Join("; ", failures.Select(f => f.ErrorMessage));
            return Result<T>.Failure(errors);
        }

        return await next(ct);
    }
}
