using FriendPeanut.Domain.Ports;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Ai;

/// <summary>
/// Stub implementation for IAiModelGateway.
/// Prevents DI resolution failure until Mohamed Nabil provides the real Ollama adapter.
/// </summary>
public class StubAiModelGateway : IAiModelGateway
{
    public Task<string> QueryAsync(string prompt, int timeoutSeconds = 30, CancellationToken cancellationToken = default)
    {
        // Fail-closed: Return a safe, non-hallucinated fallback message
        string fallback = "AI service is currently being configured. Please try again later.";
        return Task.FromResult(fallback);
    }
}
