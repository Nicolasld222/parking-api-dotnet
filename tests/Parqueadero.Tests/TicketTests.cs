using Parqueadero.Domain;

namespace Parqueadero.Tests;

public class TicketTests
{
    private static readonly DateTime Ingreso = new(2026, 1, 15, 8, 0, 0, DateTimeKind.Utc);
    private static Tarifa TarifaCarro() => new(TipoVehiculo.Carro, 4000, 30000, 10, 5);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0)]          // justo en la gracia
    [InlineData(11, 4000)]       // pasada la gracia se cobra la hora completa
    [InlineData(60, 4000)]
    [InlineData(61, 8000)]
    [InlineData(420, 28000)]
    [InlineData(480, 30000)]     // 8 h serían 32000: aplica el tope
    [InlineData(1440, 30000)]    // 24 h exactas
    [InlineData(1441, 34000)]    // día + fracción
    [InlineData(2880, 60000)]
    public void Calcula_el_valor_segun_los_minutos(int minutos, decimal esperado)
    {
        var ticket = new Ticket("ABC123", TarifaCarro(), Ingreso);

        Assert.Equal(esperado, ticket.CalcularValor(Ingreso.AddMinutes(minutos)));
    }

    [Fact]
    public void Cambiar_la_tarifa_no_afecta_tickets_abiertos()
    {
        var tarifa = TarifaCarro();
        var ticket = new Ticket("ABC123", tarifa, Ingreso);

        tarifa.Actualizar(9000, 90000, 0, 5);

        Assert.Equal(4000, ticket.CalcularValor(Ingreso.AddHours(1)));
    }

    [Fact]
    public void No_permite_cerrar_dos_veces()
    {
        var ticket = new Ticket("ABC123", TarifaCarro(), Ingreso);
        ticket.RegistrarSalida(Ingreso.AddHours(1));

        Assert.Throws<ReglaNegocioException>(() => ticket.RegistrarSalida(Ingreso.AddHours(2)));
        Assert.Equal(4000, ticket.ValorPagado);
    }

    [Fact]
    public void Normaliza_la_placa() => Assert.Equal("ABC123", Placa.Normalizar(" abc-123 "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("ABC$12")]
    [InlineData("ABCDEFGHIJK")]
    public void Rechaza_placas_invalidas(string? placa) =>
        Assert.Throws<ReglaNegocioException>(() => Placa.Normalizar(placa));

    [Theory]
    [InlineData(-1, 100, 0, 1)]
    [InlineData(100, 50, 0, 1)]
    [InlineData(100, 200, 61, 1)]
    [InlineData(100, 200, 0, -1)]
    public void Rechaza_tarifas_invalidas(decimal hora, decimal maximo, int gracia, int cupos) =>
        Assert.Throws<ReglaNegocioException>(() => TarifaCarro().Actualizar(hora, maximo, gracia, cupos));
}
