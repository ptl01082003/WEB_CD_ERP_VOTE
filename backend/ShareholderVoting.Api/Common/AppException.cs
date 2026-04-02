namespace ShareholderVoting.Api.Common;

public sealed class AppException : Exception
{
    public AppException(string code, string message, int statusCode = StatusCodes.Status400BadRequest)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    public string Code { get; }
    public int StatusCode { get; }
}

public sealed record ApiErrorEnvelope(ApiErrorBody Error);
public sealed record ApiErrorBody(string Code, string Message, string? CorrelationId);
