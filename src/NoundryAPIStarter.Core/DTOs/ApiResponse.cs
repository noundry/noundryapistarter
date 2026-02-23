namespace NoundryAPIStarter.Core.DTOs;

public record ApiResponse<T>(
    bool Success,
    T? Data = default,
    string? Message = null,
    IEnumerable<string>? Errors = null);

public record PagedApiResponse<T>(
    bool Success,
    IEnumerable<T> Data,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    string? Message = null);

public static class ApiResponseExtensions
{
    public static ApiResponse<T> ToSuccess<T>(this T data, string? message = null)
        => new(true, data, message);

    public static ApiResponse<T> ToError<T>(string message, IEnumerable<string>? errors = null)
        => new(false, default, message, errors);

    public static PagedApiResponse<T> ToPagedSuccess<T>(
        this IEnumerable<T> data,
        int page,
        int pageSize,
        int totalCount,
        string? message = null)
        => new(
            true,
            data,
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling((double)totalCount / pageSize),
            message);
}
