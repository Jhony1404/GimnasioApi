using System.Text.Json;
using GimnasioApi.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Middleware;

/// <summary>
/// Manejo centralizado de errores: captura cualquier excepción no controlada
/// y responde siempre con el formato estándar RFC 7807 (application/problem+json).
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "Error después de iniciar la respuesta; no se puede reescribir.");
                throw;
            }
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        int status;
        string title;
        string detail;

        switch (ex)
        {
            case AppException appEx:
                status = appEx.StatusCode;
                title = appEx.Title;
                detail = appEx.Message;
                _logger.LogWarning("{Title}: {Detail}", title, detail);
                break;

            case DbUpdateException dbEx:
                status = StatusCodes.Status409Conflict;
                title = "Error de integridad de datos";
                detail = "La operación viola una restricción de la base de datos (valor duplicado, referencia inexistente o regla CHECK).";
                if (_env.IsDevelopment())
                    detail += " Detalle: " + (dbEx.InnerException?.Message ?? dbEx.Message);
                _logger.LogError(dbEx, "Error de base de datos");
                break;

            case BadHttpRequestException badReq:
                status = StatusCodes.Status400BadRequest;
                title = "Solicitud inválida";
                detail = badReq.Message;
                break;

            default:
                status = StatusCodes.Status500InternalServerError;
                title = "Error interno del servidor";
                detail = _env.IsDevelopment() ? ex.Message : "Ocurrió un error inesperado. Intente nuevamente.";
                _logger.LogError(ex, "Error no controlado");
                break;
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        problem.Extensions["timestamp"] = DateTime.UtcNow;

        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json");
    }
}
