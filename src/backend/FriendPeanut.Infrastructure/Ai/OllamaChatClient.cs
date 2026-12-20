using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using FriendPeanut.Domain.Ports;

namespace FriendPeanut.Infrastructure.Ai;

public class OllamaResponse
{
    public string Model { get; set; } = "";
    public string Response { get; set; } = "";
}

public class OllamaChatClient : IAiModelGateway
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _model;
    private readonly ILogger<OllamaChatClient> _logger;

    public OllamaChatClient(HttpClient httpClient, IConfiguration config, ILogger<OllamaChatClient> logger)
    {
        _httpClient = httpClient;
        _baseUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
        _model = config["Ollama:Model"] ?? "llama3";
        _logger = logger;
    }

    public async Task<string> QueryAsync(string prompt, int maxTokens, CancellationToken ct)
    {
        try
        {
            var payload = new 
            { 
                model = _model, 
                prompt = prompt, 
                stream = false, 
                options = new { num_predict = maxTokens } 
            };
            
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync(_baseUrl + "/api/generate", content, ct);
            response.EnsureSuccessStatusCode();
            
            var responseString = await response.Content.ReadAsStringAsync(ct);
            var result = JsonSerializer.Deserialize<OllamaResponse>(responseString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            return result?.Response ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ollama generation failed for prompt: {Prompt}", prompt);
            throw new InvalidOperationException("AI service unavailable.", ex);
        }
    }
}
