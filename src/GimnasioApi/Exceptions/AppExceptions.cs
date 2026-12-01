using Microsoft.AspNetCore.Http;

namespace GimnasioApi.Exceptions;

/// <summary>
/// Excepción base de la aplicación. El middleware de errores la convierte en una
/// respuesta ProblemDetails con el código HTTP indicado.
/// </summary>
public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    protected AppException(string message, int statusCode, string title) : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }
}

/// <summary>404 – el recurso solicitado no existe.</summary>
public class NotFoundException : AppException
{
    public NotFoundException(string message)
        : base(message, StatusCodes.Status404NotFound, "Recurso no encontrado") { }
}

/// <summary>400 – se incumple una regla de negocio.</summary>
public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message)
        : base(message, StatusCodes.Status400BadRequest, "Regla de negocio incumplida") { }
}

/// <summary>409 – conflicto con el estado actual (duplicados, registros abiertos, etc.).</summary>
public class ConflictException : AppException
{
    public ConflictException(string message)
        : base(message, StatusCodes.Status409Conflict, "Conflicto") { }
}

/// <summary>401 – credenciales o token inválidos.</summary>
public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message)
        : base(message, StatusCodes.Status401Unauthorized, "No autorizado") { }
}

/// <summary>403 – el usuario está autenticado pero no puede acceder al recurso.</summary>
public class ForbiddenException : AppException
{
    public ForbiddenException(string message)
        : base(message, StatusCodes.Status403Forbidden, "Acceso denegado") { }
}
