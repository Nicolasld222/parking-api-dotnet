namespace Parqueadero.Domain;

/// <summary>
/// Estadía de un vehículo. Copia la tarifa al ingresar, así un cambio de precios
/// no afecta a los vehículos que ya estaban adentro.
/// </summary>
public class Ticket
{
    public int Id { get; private set; }
    public string Placa { get; private set; } = "";
    public TipoVehiculo Tipo { get; private set; }
    public DateTime IngresoUtc { get; private set; }
    public DateTime? SalidaUtc { get; private set; }
    public decimal? ValorPagado { get; private set; }

    public decimal ValorHora { get; private set; }
    public decimal ValorMaximoDia { get; private set; }
    public int MinutosGracia { get; private set; }

    private Ticket() { }

    public Ticket(string placa, Tarifa tarifa, DateTime ingresoUtc)
    {
        Placa = Domain.Placa.Normalizar(placa);
        Tipo = tarifa.Tipo;
        ValorHora = tarifa.ValorHora;
        ValorMaximoDia = tarifa.ValorMaximoDia;
        MinutosGracia = tarifa.MinutosGracia;
        IngresoUtc = ingresoUtc;
    }

    /// <summary>
    /// Cobra por hora o fracción, con un tope por cada 24 horas.
    /// No cobra si la estadía completa cabe en los minutos de gracia.
    /// </summary>
    public decimal CalcularValor(DateTime momentoUtc)
    {
        var estadia = momentoUtc - IngresoUtc;
        if (estadia <= TimeSpan.FromMinutes(MinutosGracia))
            return 0;

        var resto = estadia - TimeSpan.FromDays(estadia.Days);
        var horas = (int)Math.Ceiling(resto.TotalHours);

        return estadia.Days * ValorMaximoDia + Math.Min(horas * ValorHora, ValorMaximoDia);
    }

    public void RegistrarSalida(DateTime momentoUtc)
    {
        if (SalidaUtc is not null)
            throw new ReglaNegocioException(TipoError.Conflicto, "Este ticket ya fue cerrado.");

        ValorPagado = CalcularValor(momentoUtc);
        SalidaUtc = momentoUtc;
    }
}
