using FriendPeanut.Domain.Ai;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Domain.Shared;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Ai;

public record StartAiConversationCommand(Guid UserId, string InitialPrompt);

public record AiConversationDto(Guid Id, Guid OwnerUserId, string InitialPrompt, string? InitialResponse);

public interface IAiConversationRepository
{
    Task AddAsync(AiConversation conversation, CancellationToken ct);
    Task<AiConversation?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class StartAiConversationHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IAiConversationRepository _repo;
    private readonly IAiModelGateway _aiGateway;

    public StartAiConversationHandler(IAiConversationRepository repo, IAiModelGateway aiGateway)
    {
        _repo = repo;
        _aiGateway = aiGateway;
    }

    public async Task<AiConversationDto> HandleAsync(StartAiConversationCommand cmd, CancellationToken ct)
    {
        if (cmd.UserId == Guid.Empty)
            throw new DomainException("Unauthorized: User ID is required.");
        if (string.IsNullOrWhiteSpace(cmd.InitialPrompt))
            throw new DomainException("Initial prompt is required.");

        var conversation = new AiConversation(Guid.NewGuid(), cmd.UserId);
        conversation.AddUserMessage(cmd.InitialPrompt.Trim());
        
        try 
        {
            // Envelope supplies authenticated user context without changing IAiModelGateway signature.
            var envelope = JsonSerializer.Serialize(new { userId = cmd.UserId, prompt = cmd.InitialPrompt.Trim() }, JsonOptions);
            var response = await _aiGateway.QueryAsync(envelope, 30, ct);
            var source = response.Contains("\"toolResult\"", StringComparison.OrdinalIgnoreCase) ? "ai-read-tools" : "grounded-gateway";
            conversation.AddAssistantMessage(response, source);
        }
        catch 
        {
            conversation.AddAssistantMessage("{\"status\":\"unavailable\",\"message\":\"The AI service is currently unavailable. Please try again later.\"}", "grounded-gateway");
        }

        await _repo.AddAsync(conversation, ct);
        await _repo.SaveChangesAsync(ct);

        return new AiConversationDto(
            conversation.Id, 
            conversation.OwnerUserId, 
            cmd.InitialPrompt, 
            conversation.Messages.LastOrDefault()?.Content
        );
    }
}
