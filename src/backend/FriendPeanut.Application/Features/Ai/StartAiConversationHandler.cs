using FriendPeanut.Domain.Ai;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Domain.Shared;
using System;
using System.Linq;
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

        var conversation = new AiConversation(Guid.NewGuid(), cmd.UserId);
        conversation.AddUserMessage(cmd.InitialPrompt);
        
        try 
        {
            var response = await _aiGateway.QueryAsync(cmd.InitialPrompt, 30, ct);
            // AI-03: Grounded answer with source reference (null for now, but structured correctly)
            conversation.AddAssistantMessage(response, null);
        }
        catch 
        {
            // AI-03: Grounded fallback, do not store raw exception
            conversation.AddAssistantMessage("The AI service is currently unavailable. Please try again later.", null);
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
