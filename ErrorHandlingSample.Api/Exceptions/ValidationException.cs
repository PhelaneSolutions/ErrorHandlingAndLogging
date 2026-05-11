using System.Collections.Immutable;

namespace ErrorHandlingSample.Api.Exceptions;

public sealed class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors, string? message = null) : base(message ?? "One or more validation errors occurred")
    {
        Errors = errors.ToImmutableDictionary();
    }
}
