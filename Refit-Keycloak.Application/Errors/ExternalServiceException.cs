namespace RefitKeycloak.Application.Errors;

/// <summary>An external dependency failed. Keeps Refit and HTTP details out of the callers.</summary>
public sealed class ExternalServiceException(string message, bool timedOut, Exception innerException)
    : Exception(message, innerException)
{
    public bool TimedOut { get; } = timedOut;
}
