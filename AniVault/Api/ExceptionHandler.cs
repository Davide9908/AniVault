using AniVault.Services.Extensions;
using Microsoft.AspNetCore.Diagnostics;

namespace AniVault.Api;

public class ExceptionHandler: IExceptionHandler
{
    private readonly ILogger<ExceptionHandler> _log;
    public ExceptionHandler(ILogger<ExceptionHandler> log)
    {
        _log = log;
    }
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _log.Error(exception, "An error occured in api {apiName} with message {message}", httpContext.Items["__OriginalEndpoint"], exception.Message);
        return ValueTask.FromResult(true);
    }
}