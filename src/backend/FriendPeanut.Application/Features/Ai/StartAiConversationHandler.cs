using FriendPeanut.Domain.Ai;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Ai;

public record StartConversationCommand(Guid UserId, string InitialPrompt);
public record ConversationDto(Guid Id, string LastAssistantResponse);

public interface IAiConversationRepository
{
    Task<AiConversation?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(AiConversation conv, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class StartAiConversationHandler
{
    private readonly IAiConversationRepository _repo;
    private readonly IAiModelGateway _modelGateway; // AI-02: Bounded port

    public StartAiConversationHandler(IAiConversationRepository repo, IAiModelGateway modelGateway)
    {
        _repo = repo;
        _modelGateway = modelGateway;
    }

    public async Task<ConversationDto> HandleAsync(StartConversationCommand cmd, CancellationToken ct)
    {
        var conv = new AiConversation(Guid.NewGuid(), cmd.UserId);
        conv.AddUserMessage(cmd.InitialPrompt);

        // AI-03: Grounded answers and fallback. 
        // In production, this calls Mohamed's Ollama adapter with strict timeouts.
        string assistantResponse;
        try 
        {
            assistantResponse = await _modelGateway.QueryAsync(cmd.InitialPrompt, timeoutSeconds: 30, cancellationToken: ct);
        }
        catch (Exception) 
        {
            assistantResponse = "I am currently unavailable. Please try again later.";
        }

        conv.AddAssistantMessage(assistantResponse, null);
        
        await _repo.AddAsync(conv, ct);
        await _repo.SaveChangesAsync(ct);

        return new ConversationDto(conv.Id, assistantResponse);
    }
}
