using System;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Api.Common;

/// <summary>
/// Standard API response wrapper following REST best practices.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ApiResponse<T> FromResult(Result<T> result)
    {
        return new ApiResponse<T>
        {
            Success = result.IsSuccess,
            Data = result.IsSuccess ? result.Value : default,
            Error = result.IsSuccess ? null : result.Error
        };
    }

    public static ApiResponse<T> Ok(T data) => new() { Success = true, Data = data };
    public static ApiResponse<T> Fail(string error) => new() { Success = false, Error = error };
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Ok() => new() { Success = true };
    public new static ApiResponse Fail(string error) => new() { Success = false, Error = error };
}

