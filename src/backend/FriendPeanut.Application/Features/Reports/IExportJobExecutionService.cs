using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Reports;

public interface IExportJobExecutionService
{
    Task<int> ProcessPendingAsync(int batchSize, CancellationToken ct);
}
