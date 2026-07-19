using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UrlShortener.Api.Domain.Exceptions;
using UrlShortener.Api.Dtos;

namespace UrlShortener.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        IOptions<JsonOptions> jsonOptions,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _jsonOptions = jsonOptions.Value.JsonSerializerOptions;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (LinkNotFoundException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (LinkGoneException ex)
        {
            await WriteErrorAsync(
                context,
                StatusCodes.Status410Gone,
                ex.Message,
                ex.Reason.ToString().ToLowerInvariant());
        }
        catch (SlugAlreadyTakenException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (SlugReservedException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.");
        }
    }

    private async Task WriteErrorAsync(HttpContext context, int statusCode, string message, string? reason = null)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var error = new ErrorResponse(message, reason);
        await context.Response.WriteAsync(JsonSerializer.Serialize(error, _jsonOptions));
    }
}
