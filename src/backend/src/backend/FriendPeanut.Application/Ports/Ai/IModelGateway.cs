using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Ports.Ai;

// Exact contract from doc_friend SPECIFICATION.md Section 5
public record AiToolCard(string Tool, string Title, List<string> Columns, List<List<string>> Rows, List<AiSourceReference> Sources, AiOpenLink? Open);
public record AiSourceReference(string ResourceType, Guid ResourceId);
public record AiOpenLink(string Route, Guid ResourceId);

public record AiModelResponse(Guid MessageId, string Mode, string Text, DateTime AsOfUtc, List<AiToolCard> Cards, List<string> Warnings, string TraceId);

public interface IModelGateway
{
    // Mohamed Nabil implements this in Infrastructure/Ai/Ollama/OllamaModelGateway.cs
    Task<AiModelResponse> GenerateGroundedResponseAsync(string prompt, IEnumerable<string> allowedToolNames, Guid currentUserId, CancellationToken ct);
}
