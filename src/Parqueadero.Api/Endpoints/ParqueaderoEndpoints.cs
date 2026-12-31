using Parqueadero.Api.Servicios;
using Parqueadero.Domain;

namespace Parqueadero.Api.Endpoints;

public static class ParqueaderoEndpoints
{
    public static void MapParqueadero(this IEndpointRouteBuilder app)
    {
        // Cuando exista JWT, la autorización se agrega a este grupo.
        var api = app.MapGroup("/api");

        api.MapGet("/cupos", (ParqueaderoService s, CancellationToken ct) => s.ListarCuposAsync(ct));

        api.MapGet("/tickets/activos", (ParqueaderoService s, CancellationToken ct) => s.ListarActivosAsync(ct));
        api.MapPost("/tickets", async (IngresoRequest datos, ParqueaderoService s, CancellationToken ct) =>
        {
            var ticket = await s.IngresarAsync(datos, ct);
            return TypedResults.Created($"/api/tickets/{ticket.Placa}", ticket);
        });
        api.MapGet("/tickets/{placa}", (string placa, ParqueaderoService s, CancellationToken ct) =>
            s.CotizarAsync(placa, ct));
        api.MapPost("/tickets/{placa}/salida", (string placa, ParqueaderoService s, CancellationToken ct) =>
            s.RegistrarSalidaAsync(placa, ct));

        api.MapGet("/tarifas", (ParqueaderoService s, CancellationToken ct) => s.ListarTarifasAsync(ct));
        api.MapPut("/tarifas/{tipo}", (TipoVehiculo tipo, TarifaRequest datos, ParqueaderoService s, CancellationToken ct) =>
            s.ActualizarTarifaAsync(tipo, datos, ct));

        api.MapGet("/reportes/diario", (DateOnly? fecha, ParqueaderoService s, CancellationToken ct) =>
            s.ReporteDiarioAsync(fecha, ct));
    }
}
