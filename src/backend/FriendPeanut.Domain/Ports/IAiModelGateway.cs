using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Domain.Ports;

/// <summary>
/// AI-02: Bounded Backend port for server-local Ollama integration.
/// Owned by Mohamed Nabil's runtime; Mayar integrates this contract with strict timeouts.
/// </summary>
public interface IAiModelGateway
{
    Task<string> QueryAsync(string prompt, int timeoutSeconds = 30, CancellationToken cancellationToken = default);
}
