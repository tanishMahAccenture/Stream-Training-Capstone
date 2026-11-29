using Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace backend;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Run the next step in the HTTP pipeline, including the controller.
            await _next(context);
        }
        catch (Exception exception)
        {
            // Once a response has started, it cannot be replaced with an error response.
            if (context.Response.HasStarted)
            {
                throw;
            }

            if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            {
                context.Response.StatusCode = 499;
                return;
            }

            int status = StatusCodes.Status500InternalServerError;
            string detail = "An unexpected error occurred. See the server log using the trace ID.";

            if (exception is ServiceException serviceException)
            {
                status = serviceException.StatusCode;
                detail = serviceException.Message;
            }
            else if (exception is DbUpdateConcurrencyException)
            {
                status = StatusCodes.Status409Conflict;
                detail = "This request was changed by another operation. Refresh it and try again.";
            }
            else
            {
                _logger.LogError(exception, "Request failed. Trace ID: {TraceId}", context.TraceIdentifier);
            }

            await Results.Problem(statusCode: status, title: ReasonPhrases.GetReasonPhrase(status), detail: detail,
                extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier })
                .ExecuteAsync(context);
        }
    }
}
