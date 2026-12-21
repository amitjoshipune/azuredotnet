namespace AppraisalFunctions.Errors;

public enum ApiErrorCode
{
    ValidationError,
    InvalidJson,
    AuthenticationRequired,
    InternalError
}

public sealed record ApiError(ApiErrorCode Code, string Message, object? Details = null);

public sealed record ApiErrorResponse(ApiError Error);
