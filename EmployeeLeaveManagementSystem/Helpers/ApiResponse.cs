using System.Text.Json.Serialization;

namespace EmployeeLeaveManagementSystem.Helpers;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ApiError>? Errors { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string CorrelationId { get; set; } = CorrelationContext.Current ?? string.Empty;

    public static ApiResponse<T> Ok(T? data, string message = "Success", int statusCode = StatusCodes.Status200OK) => new()
    {
        Success = true, StatusCode = statusCode, Message = message, Data = data
    };

    public static ApiResponse<T> Fail(string message, int statusCode = StatusCodes.Status400BadRequest, List<ApiError>? errors = null) => new()
    {
        Success = false, StatusCode = statusCode, Message = message, Data = default, Errors = errors
    };
}
