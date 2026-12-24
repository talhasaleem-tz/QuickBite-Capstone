namespace QuickBite.Api.Common;

// Domain exceptions. Services and entities throw these; the GlobalExceptionHandler
// turns each one into the right HTTP status code. Controllers never catch them.

/// <summary>404 - the restaurant, dish, customer or order does not exist.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>409 - duplicate data, or a status change that is not allowed from the current status.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>422 - the request is well formed, but a business rule blocks it.</summary>
public class BusinessRuleException(string message, IReadOnlyList<string>? details = null) : Exception(message)
{
    /// <summary>Extra information, e.g. the names of the problem dishes (US-10 AC6).</summary>
    public IReadOnlyList<string> Details { get; } = details ?? [];
}
