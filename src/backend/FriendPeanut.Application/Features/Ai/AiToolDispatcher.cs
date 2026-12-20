using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai;

public interface IAiToolDispatcher
{
    Task<string> ExecuteAsync(string toolName, string parametersJson, Guid currentUserId, CancellationToken ct);
    IReadOnlyCollection<string> ListToolNames();
}

public sealed class AiToolDispatcher : IAiToolDispatcher
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IReadOnlyDictionary<string, IAiReadTool> _tools;
    private readonly IAiAuthorization _authorization;

    public AiToolDispatcher(IEnumerable<IAiReadTool> tools, IAiAuthorization authorization)
    {
        _tools = tools.ToDictionary(t => t.ToolName, StringComparer.OrdinalIgnoreCase);
        _authorization = authorization;
    }

    public IReadOnlyCollection<string> ListToolNames() => _tools.Keys.OrderBy(x => x).ToArray();

    public async Task<string> ExecuteAsync(string toolName, string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(toolName))
            return AiToolJson.Error("invalid_tool", "Tool name is required.");

        if (currentUserId == Guid.Empty)
            return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { permission = PermissionCatalog.AiUse });

        var authorized = await _authorization.CanUseAiAsync(currentUserId, ct);
        if (!authorized)
            return AiToolJson.Error("forbidden", "Caller lacks required permission.", new { permission = PermissionCatalog.AiUse });

        if (!_tools.TryGetValue(toolName.Trim(), out var tool))
            return AiToolJson.Error("unknown_tool", "Requested tool is not registered.", new { toolName, available = ListToolNames() });

        try
        {
            return await tool.ExecuteAsync(parametersJson ?? "{}", currentUserId, ct);
        }
        catch (JsonException)
        {
            return AiToolJson.Error("invalid_parameters", "Parameters JSON is invalid.", new { tool = tool.ToolName });
        }
        catch (Exception)
        {
            return AiToolJson.Error("tool_failed", "Tool execution failed.", new { tool = tool.ToolName });
        }
    }
}

public static class AiToolJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = false };

    public static string Ok(string tool, object data)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["status"] = "ok",
            ["tool"] = tool,
            ["data"] = data
        }, Options);
    }

    public static string Error(string code, string message, object? details = null)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["status"] = "error",
            ["code"] = code,
            ["message"] = message,
            ["details"] = details
        }, Options);
    }

    public static string Unavailable(string tool, string reason, object? details = null)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["status"] = "unavailable",
            ["tool"] = tool,
            ["reason"] = reason,
            ["details"] = details
        }, Options);
    }
}

public static class AiToolArgs
{
    public static Dictionary<string, JsonElement> Parse(string? parametersJson)
    {
        if (string.IsNullOrWhiteSpace(parametersJson))
            return new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(parametersJson);
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new JsonException("Parameters must be a JSON object.");

        var dict = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in doc.RootElement.EnumerateObject())
            dict[prop.Name] = prop.Value.Clone();
        return dict;
    }

    public static string? GetString(Dictionary<string, JsonElement> args, params string[] names)
    {
        foreach (var name in names)
        {
            if (!args.TryGetValue(name, out var el)) continue;
            if (el.ValueKind == JsonValueKind.String) return el.GetString();
            if (el.ValueKind == JsonValueKind.Number || el.ValueKind == JsonValueKind.True || el.ValueKind == JsonValueKind.False)
                return el.ToString();
        }
        return null;
    }

    public static Guid? GetGuid(Dictionary<string, JsonElement> args, params string[] names)
    {
        var raw = GetString(args, names);
        return Guid.TryParse(raw, out var g) ? g : null;
    }

    public static int GetInt(Dictionary<string, JsonElement> args, int fallback, params string[] names)
    {
        var raw = GetString(args, names);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }

    public static DateTime? GetDateTime(Dictionary<string, JsonElement> args, params string[] names)
    {
        var raw = GetString(args, names);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt))
            return dt;
        if (DateTime.TryParse(raw, out dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        return null;
    }

    public static bool? GetBool(Dictionary<string, JsonElement> args, params string[] names)
    {
        foreach (var name in names)
        {
            if (!args.TryGetValue(name, out var el)) continue;
            if (el.ValueKind == JsonValueKind.True) return true;
            if (el.ValueKind == JsonValueKind.False) return false;
            if (el.ValueKind == JsonValueKind.String && bool.TryParse(el.GetString(), out var b)) return b;
        }
        return null;
    }

    public static string? ExtractPartyCode(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var m = Regex.Match(text, @"\b(?:party\s*code|party|code)\s*[:#=]?\s*([A-Za-z0-9_-]{2,64})\b", RegexOptions.IgnoreCase);
        if (m.Success) return m.Groups[1].Value;
        m = Regex.Match(text, @"\b([A-Za-z]{1,8}-\d{1,10}|P-\d{1,10})\b", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : null;
    }
}
