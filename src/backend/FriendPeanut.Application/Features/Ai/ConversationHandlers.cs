using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Ai;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Application.Features.Ai;

public record GetAiConversationQuery(Guid ConversationId, Guid RequestingUserId);

public sealed class GetConversationHandler
{
    private readonly IAiConversationRepository _repo;

    public GetConversationHandler(IAiConversationRepository repo)
    {
        _repo = repo;
    }

    public async Task<AiConversationDetailDto?> HandleAsync(GetAiConversationQuery query, CancellationToken ct)
    {
        if (query.RequestingUserId == Guid.Empty)
            throw new DomainException("Unauthorized: User ID is required.");

        var conversation = await _repo.GetByIdAsync(query.ConversationId, ct);
        if (conversation is null)
            return null;

        conversation.EnsureOwner(query.RequestingUserId);

        return new AiConversationDetailDto(
            conversation.Id,
            conversation.OwnerUserId,
            conversation.Messages.Select(m => new AiMessageDto(m.Id, m.Role, m.Content, m.SentAtUtc, m.ToolSourceReference)).ToList());
    }
}

public record AddAiMessageCommand(Guid ConversationId, Guid RequestingUserId, string Content);
public record AiMessageDto(Guid Id, string Role, string Content, DateTime SentAtUtc, string? ToolSourceReference);
public record AiConversationDetailDto(Guid Id, Guid OwnerUserId, IReadOnlyList<AiMessageDto> Messages);

public sealed class AddMessageToConversationHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IAiConversationRepository _repo;
    private readonly IAiModelGateway _aiGateway;

    public AddMessageToConversationHandler(IAiConversationRepository repo, IAiModelGateway aiGateway)
    {
        _repo = repo;
        _aiGateway = aiGateway;
    }

    public async Task<AiMessageDto> HandleAsync(AddAiMessageCommand cmd, CancellationToken ct)
    {
        if (cmd.RequestingUserId == Guid.Empty)
            throw new DomainException("Unauthorized: User ID is required.");
        if (string.IsNullOrWhiteSpace(cmd.Content))
            throw new DomainException("Message content is required.");

        var conversation = await _repo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
            throw new DomainException("Conversation not found.");

        conversation.EnsureOwner(cmd.RequestingUserId);
        var content = cmd.Content.Trim();
        conversation.AddUserMessage(content);

        string response;
        try
        {
            var envelope = JsonSerializer.Serialize(new { userId = cmd.RequestingUserId, prompt = content }, JsonOptions);
            response = await _aiGateway.QueryAsync(envelope, 30, ct);
        }
        catch
        {
            response = "{\"status\":\"unavailable\",\"message\":\"The AI service is currently unavailable. Please try again later.\"}";
        }

        var source = response.Contains("\"toolResult\"", StringComparison.OrdinalIgnoreCase) || response.Contains("\"tool\"", StringComparison.OrdinalIgnoreCase)
            ? "ai-read-tools"
            : "grounded-gateway";
        conversation.AddAssistantMessage(response, source);
        await _repo.SaveChangesAsync(ct);

        var last = conversation.Messages.Last();
        return new AiMessageDto(last.Id, last.Role, last.Content, last.SentAtUtc, last.ToolSourceReference);
    }
}
