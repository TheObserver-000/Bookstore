using Bookstore.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Bookstore.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            var problem = new ValidationProblemDetails(exception.Errors.ToDictionary(
                pair => pair.Key,
                pair => pair.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Detail = exception.Message,
                Instance = context.Request.Path,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            await WriteProblemAsync(context, problem);
        }
        catch (UnauthorizedException exception)
        {
            await WriteProblemAsync(context, CreateProblem(
                context,
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                exception.Message));
        }
        catch (NotFoundException exception)
        {
            await WriteProblemAsync(context, CreateProblem(
                context,
                StatusCodes.Status404NotFound,
                "Not Found",
                exception.Message));
        }
        catch (ConflictException exception)
        {
            await WriteProblemAsync(context, CreateProblem(
                context,
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message));
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unhandled exception occurred. TraceId: {TraceId}",
                context.TraceIdentifier);

            if (context.Response.HasStarted)
            {
                throw;
            }

            await WriteProblemAsync(context, CreateProblem(
                context,
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred."));
        }
    }

    private static ProblemDetails CreateProblem(
        HttpContext context,
        int statusCode,
        string title,
        string detail)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        return problem;
    }

    private static Task WriteProblemAsync<TProblem>(HttpContext context, TProblem problem)
        where TProblem : ProblemDetails
    {
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
