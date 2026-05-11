namespace ErrorHandlingSample.Api.Exceptions;

public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException(string? message = null) : base(message ?? "Unauthorized") { }
}
