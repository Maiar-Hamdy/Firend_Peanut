using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Common;

public interface ICommandHandler<in TCommand, TResult> where TCommand : notnull
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : notnull
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
