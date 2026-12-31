using Microsoft.EntityFrameworkCore;
using Parqueadero.Api.Persistencia;
using Parqueadero.Domain;

namespace Parqueadero.Api.Servicios;

public class ParqueaderoService(ParqueaderoDbContext db, TimeProvider reloj)
{
    private DateTime AhoraUtc => reloj.GetUtcNow().UtcDateTime;

    public async Task<TicketResponse> IngresarAsync(IngresoRequest datos, CancellationToken ct)
    {
        var placa = Placa.Normalizar(datos.Placa);
        if (datos.Tipo is not { } tipo || !Enum.IsDefined(tipo))
            throw new ReglaNegocioException(TipoError.DatosInvalidos, "Indica el tipo de vehículo.");

        // En SQLite la transacción bloquea la escritura desde el inicio: dos ingresos
        // simultáneos no pueden ocupar el mismo último cupo.
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (await db.Tickets.AnyAsync(t => t.Placa == placa && t.SalidaUtc == null, ct))
            throw new ReglaNegocioException(TipoError.Conflicto, $"El vehículo {placa} ya está adentro.");

        var tarifa = await BuscarTarifaAsync(tipo, ct);
        var ocupados = await db.Tickets.CountAsync(t => t.Tipo == tipo && t.SalidaUtc == null, ct);
        if (ocupados >= tarifa.Cupos)
            throw new ReglaNegocioException(TipoError.Conflicto, $"No hay cupos disponibles para {tipo}.");

        var ticket = new Ticket(placa, tarifa, AhoraUtc);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Convertir(ticket, ticket.IngresoUtc);
    }

    public async Task<TicketResponse> CotizarAsync(string placa, CancellationToken ct) =>
        Convertir(await BuscarActivoAsync(placa, ct), AhoraUtc);

    public async Task<TicketResponse> RegistrarSalidaAsync(string placa, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var ticket = await BuscarActivoAsync(placa, ct);
        ticket.RegistrarSalida(AhoraUtc);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Convertir(ticket, AhoraUtc);
    }

    public async Task<IReadOnlyList<TicketResponse>> ListarActivosAsync(CancellationToken ct)
    {
        var ahora = AhoraUtc;
        var tickets = await db.Tickets.AsNoTracking()
            .Where(t => t.SalidaUtc == null).OrderBy(t => t.IngresoUtc).ToListAsync(ct);
        return tickets.ConvertAll(t => Convertir(t, ahora));
    }

    public async Task<IReadOnlyList<CupoResponse>> ListarCuposAsync(CancellationToken ct)
    {
        var ocupados = await db.Tickets.Where(t => t.SalidaUtc == null)
            .GroupBy(t => t.Tipo).Select(g => new { g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Cantidad, ct);

        return (await ListarTarifasAsync(ct)).Select(t =>
        {
            var usados = ocupados.GetValueOrDefault(t.Tipo);
            return new CupoResponse(t.Tipo, t.Cupos, usados, Math.Max(0, t.Cupos - usados));
        }).ToList();
    }

    public async Task<IReadOnlyList<TarifaResponse>> ListarTarifasAsync(CancellationToken ct)
    {
        var tarifas = await db.Tarifas.AsNoTracking().ToListAsync(ct);
        return tarifas.OrderBy(t => t.Tipo).Select(Convertir).ToList();
    }

    public async Task<TarifaResponse> ActualizarTarifaAsync(
        TipoVehiculo tipo, TarifaRequest datos, CancellationToken ct)
    {
        if (datos is not { ValorHora: { } hora, ValorMaximoDia: { } maximo, MinutosGracia: { } gracia, Cupos: { } cupos })
            throw new ReglaNegocioException(TipoError.DatosInvalidos, "Faltan datos de la tarifa.");

        var tarifa = await BuscarTarifaAsync(tipo, ct);
        tarifa.Actualizar(hora, maximo, gracia, cupos);
        await db.SaveChangesAsync(ct);
        return Convertir(tarifa);
    }

    /// <summary>Salidas y recaudo de un día, según la hora local del equipo.</summary>
    public async Task<ReporteResponse> ReporteDiarioAsync(DateOnly? fecha, CancellationToken ct)
    {
        var dia = fecha ?? DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        if (dia == DateOnly.MaxValue || dia == DateOnly.MinValue)
            throw new ReglaNegocioException(TipoError.DatosInvalidos, "La fecha no es válida.");

        var desde = InicioDelDiaUtc(dia);
        var hasta = InicioDelDiaUtc(dia.AddDays(1));

        var tickets = await db.Tickets.AsNoTracking()
            .Where(t => t.SalidaUtc >= desde && t.SalidaUtc < hasta)
            .OrderBy(t => t.SalidaUtc).ToListAsync(ct);

        var filas = tickets.ConvertAll(t => Convertir(t, hasta));
        return new ReporteResponse(dia, filas.Count, filas.Sum(t => t.Valor), filas);
    }

    private DateTime InicioDelDiaUtc(DateOnly dia)
    {
        var local = dia.ToDateTime(TimeOnly.MinValue);
        return DateTime.SpecifyKind(local - reloj.LocalTimeZone.GetUtcOffset(local), DateTimeKind.Utc);
    }

    private async Task<Tarifa> BuscarTarifaAsync(TipoVehiculo tipo, CancellationToken ct) =>
        await db.Tarifas.SingleOrDefaultAsync(t => t.Tipo == tipo, ct)
        ?? throw new ReglaNegocioException(TipoError.NoEncontrado, $"No hay tarifa para {tipo}.");

    private async Task<Ticket> BuscarActivoAsync(string texto, CancellationToken ct)
    {
        var placa = Placa.Normalizar(texto);
        return await db.Tickets.SingleOrDefaultAsync(t => t.Placa == placa && t.SalidaUtc == null, ct)
            ?? throw new ReglaNegocioException(TipoError.NoEncontrado, $"El vehículo {placa} no está en el parqueadero.");
    }

    private static TicketResponse Convertir(Ticket t, DateTime momentoUtc) =>
        new(t.Id, t.Placa, t.Tipo, t.IngresoUtc, t.SalidaUtc, t.ValorPagado ?? t.CalcularValor(momentoUtc));

    private static TarifaResponse Convertir(Tarifa t) =>
        new(t.Tipo, t.ValorHora, t.ValorMaximoDia, t.MinutosGracia, t.Cupos);
}
