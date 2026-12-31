using Parqueadero.Domain;

namespace Parqueadero.Api.Servicios;

public record IngresoRequest(string? Placa, TipoVehiculo? Tipo);
public record TarifaRequest(decimal? ValorHora, decimal? ValorMaximoDia, int? MinutosGracia, int? Cupos);

public record TicketResponse(
    int Id, string Placa, TipoVehiculo Tipo, DateTime IngresoUtc, DateTime? SalidaUtc, decimal Valor);
public record TarifaResponse(
    TipoVehiculo Tipo, decimal ValorHora, decimal ValorMaximoDia, int MinutosGracia, int Cupos);
public record CupoResponse(TipoVehiculo Tipo, int Total, int Ocupados, int Disponibles);
public record ReporteResponse(
    DateOnly Fecha, int Salidas, decimal TotalRecaudado, IReadOnlyList<TicketResponse> Tickets);
