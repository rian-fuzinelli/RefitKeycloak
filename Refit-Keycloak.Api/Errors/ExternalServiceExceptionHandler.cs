using Microsoft.AspNetCore.Diagnostics;
using RefitKeycloak.Application.Errors;

namespace RefitKeycloak.Api.Errors;

/// <summary>A failing dependency is 502 or 504, not a 500 of this API. Details go to the log, never to the response.</summary>
internal sealed partial class ExternalServiceExceptionHandler(IProblemDetailsService problems, ILogger<ExternalServiceExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ExternalServiceException failure)
        {
            return false;
        }

        LogFailure(failure);
        httpContext.Response.StatusCode = failure.TimedOut ? StatusCodes.Status504GatewayTimeout : StatusCodes.Status502BadGateway;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = httpContext.Response.StatusCode, Title = failure.Message },
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "External service failure")]
    private partial void LogFailure(ExternalServiceException exception);
}
