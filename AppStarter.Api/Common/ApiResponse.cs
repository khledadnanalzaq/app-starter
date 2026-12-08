namespace AppStarter.Api.Common
{
    /// <summary>
    /// The ONE shape of every answer of the API, success or error, so an app only needs one parser:
    ///   { "success": true,  "data": {...}, "message": "..." }
    ///   { "success": false, "message": "...", "errors": ["...", "..."] }
    /// The HTTP status code says what happened (200, 201, 400, 401, 404...); this body explains it.
    /// </summary>
    public class ApiResponse<T>
    {
        public bool Success { get; init; }
        public T? Data { get; init; }
        public string? Message { get; init; }
        public IReadOnlyList<string> Errors { get; init; } = [];
    }

    public static class ApiResponse
    {
        public static ApiResponse<T> Ok<T>(T data, string? message = null)
            => new() { Success = true, Data = data, Message = message };

        public static ApiResponse<object> Ok(string? message = null)
            => new() { Success = true, Message = message };

        public static ApiResponse<object> Fail(string message, IEnumerable<string>? errors = null)
            => new() { Success = false, Message = message, Errors = errors?.ToList() ?? [message] };
    }

    /// <summary>A page of results: GET /api/banners?page=2&amp;pageSize=10.</summary>
    public class PagedResponse<T>
    {
        public IReadOnlyList<T> Items { get; init; } = [];
        public int TotalCount { get; init; }
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
