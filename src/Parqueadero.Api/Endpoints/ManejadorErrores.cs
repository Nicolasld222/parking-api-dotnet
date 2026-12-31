using Microsoft.AspNetCore.Diagnostics;
using Parqueadero.Domain;

namespace Parqueadero.Api.Endpoints;

/// <summary>Convierte los errores esperados en respuestas ProblemDetails con el código HTTP correcto.</summary>
public class ManejadorErrores(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken ct)
    {
        (int codigo, string mensaje) = error switch
        {
            ReglaNegocioException { Tipo: TipoError.NoEncontrado } => (404, error.Message),
            ReglaNegocioException { Tipo: TipoError.Conflicto } => (409, error.Message),
            ReglaNegocioException => (400, error.Message),
            BadHttpRequestException e => (e.StatusCode, "Los datos enviados no son válidos."),
            _ => (500, "Ocurrió un error inesperado.")
        };

        http.Response.StatusCode = codigo;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = codigo, Detail = mensaje }
        });
    }
}
