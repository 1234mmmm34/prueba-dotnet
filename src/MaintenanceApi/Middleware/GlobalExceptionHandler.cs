using MaintenanceApi.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private static readonly int[] ConstraintViolationNumbers = [547, 2601, 2627, 50001];

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, "Recurso no encontrado", e.Message),
            InvalidRequestException e => (StatusCodes.Status400BadRequest, "Solicitud inválida", e.Message),
            BusinessRuleException e => (StatusCodes.Status409Conflict, "Regla de negocio no cumplida", e.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflicto de concurrencia",
                "El registro fue modificado por otra operación. Consulta su estado actual e intenta de nuevo."),
            DbUpdateException { InnerException: SqlException sql } when ConstraintViolationNumbers.Contains(sql.Number) =>
                (StatusCodes.Status409Conflict, "Restricción de base de datos", "La operación viola una restricción de integridad de los datos."),
            _ => (StatusCodes.Status500InternalServerError, "Error interno", "Ocurrió un error inesperado.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("Petición rechazada en {Method} {Path} con {StatusCode}: {Detail}",
                httpContext.Request.Method, httpContext.Request.Path, status, detail);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            }
        });
    }
}
