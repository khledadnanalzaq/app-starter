using AppStarter.Application.Resources;

namespace AppStarter.Application.Services
{
    /// <summary>
    /// What happened: the admin panel only looks at Success/Message, the API turns Status into an HTTP status code
    /// (Failed -> 400, NotFound -> 404, Unauthorized -> 401, Conflict -> 409).
    /// </summary>
    public enum OperationStatus
    {
        Succeeded = 0,
        Failed = 1,
        NotFound = 2,
        Unauthorized = 3,
        Conflict = 4
    }

    public class OperationResult
    {
        public bool Success { get; }
        public string Message { get; }
        public int ReturnId { get; }
        public OperationStatus Status { get; }

        private OperationResult(OperationStatus status, string message, int returnId = 0)
        {
            Success = status == OperationStatus.Succeeded;
            Status = status;
            Message = message;
            ReturnId = returnId;
        }

        public static OperationResult Succeeded(string? message = null, int returnId = 0)
            => new(OperationStatus.Succeeded, message ?? Global.OperationSuccess, returnId);

        public static OperationResult Failure(string? message = null)
            => new(OperationStatus.Failed, message ?? Global.Failed);

        public static OperationResult NotFound(string? message = null)
            => new(OperationStatus.NotFound, message ?? Global.NotFound);

        public static OperationResult Unauthorized(string? message = null)
            => new(OperationStatus.Unauthorized, message ?? Global.Unauthorized);

        public static OperationResult Conflict(string? message = null)
            => new(OperationStatus.Conflict, message ?? Global.Failed);
       
    }

    public class OperationResult<T>
    {
        public bool Success { get; }
        public string Message { get; }
        public T? Data { get; }
        public int ReturnId { get; }
        public OperationStatus Status { get; }

        private OperationResult(OperationStatus status, string message, T? data = default, int returnId = 0)
        {
            Success = status == OperationStatus.Succeeded;
            Status = status;
            Message = message;
            Data = data;
            ReturnId = returnId;
        }

        public static OperationResult<T> Succeeded(T data, string? message = null, int returnId = 0)
            => new(OperationStatus.Succeeded, message ?? Global.OperationSuccess, data, returnId);

        public static OperationResult<T> Failure(string? message = null)
            => new(OperationStatus.Failed, message ?? Global.Failed);

        public static OperationResult<T> NotFound(string? message = null)
            => new(OperationStatus.NotFound, message ?? Global.NotFound);

        public static OperationResult<T> Unauthorized(string? message = null)
            => new(OperationStatus.Unauthorized, message ?? Global.Unauthorized);

        public static OperationResult<T> Conflict(string? message = null)
            => new(OperationStatus.Conflict, message ?? Global.Failed);

    }
}
