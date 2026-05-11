namespace ErrorHandlingSample.Api.Exceptions;

public sealed class NotFoundException : Exception
{
    public NotFoundException(string? message = null) : base(message ?? "The requested resource was not found") { }
}
