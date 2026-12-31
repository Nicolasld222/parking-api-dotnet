using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Parqueadero.Tests;

/// <summary>Prueba la API completa; cada prueba usa su propia base SQLite temporal.</summary>
public sealed class ApiTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"parqueadero-{Guid.NewGuid():N}.db");
    private readonly Reloj _reloj = new();
    private readonly WebApplicationFactory<Program> _app;
    private readonly HttpClient _http;

    public ApiTests()
    {
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("BaseDatos:Ruta", _ruta);
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(_reloj));
        });
        _http = _app.CreateClient();
    }

    [Fact]
    public async Task Ingreso_cotizacion_salida_y_reporte()
    {
        var ingreso = await Ingresar("abc-123");
        Assert.Equal(HttpStatusCode.Created, ingreso.StatusCode);
        Assert.Equal(1, await Ocupados());

        _reloj.Avanzar(TimeSpan.FromMinutes(90));
        var cotizacion = await _http.GetFromJsonAsync<JsonElement>("/api/tickets/ABC123");
        Assert.Equal(8000, cotizacion.GetProperty("valor").GetDecimal());
        Assert.EndsWith("Z", cotizacion.GetProperty("ingresoUtc").GetString());

        var salida = await _http.PostAsync("/api/tickets/ABC123/salida", null);
        Assert.Equal(HttpStatusCode.OK, salida.StatusCode);
        Assert.Equal(0, await Ocupados());

        var reporte = await _http.GetFromJsonAsync<JsonElement>("/api/reportes/diario");
        Assert.Equal(1, reporte.GetProperty("salidas").GetInt32());
        Assert.Equal(8000, reporte.GetProperty("totalRecaudado").GetDecimal());

        Assert.Equal(HttpStatusCode.NotFound, (await _http.PostAsync("/api/tickets/ABC123/salida", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Ingresar("ABC123")).StatusCode);
    }

    [Fact]
    public async Task El_reporte_usa_el_dia_local()
    {
        // 23:30 del 15 de enero en Colombia ya es 16 de enero en UTC.
        await Ingresar("ABC123");
        _reloj.Avanzar(TimeSpan.FromHours(15.5));
        await _http.PostAsync("/api/tickets/ABC123/salida", null);

        var dia15 = await _http.GetFromJsonAsync<JsonElement>("/api/reportes/diario?fecha=2026-01-15");
        var dia16 = await _http.GetFromJsonAsync<JsonElement>("/api/reportes/diario?fecha=2026-01-16");
        Assert.Equal(1, dia15.GetProperty("salidas").GetInt32());
        Assert.Equal(0, dia16.GetProperty("salidas").GetInt32());
    }

    [Fact]
    public async Task Rechaza_un_vehiculo_que_ya_esta_adentro()
    {
        await Ingresar("ABC123");
        Assert.Equal(HttpStatusCode.Conflict, (await Ingresar("abc 123")).StatusCode);
    }

    [Fact]
    public async Task Ingresos_simultaneos_no_superan_los_cupos()
    {
        var tarifa = new { valorHora = 4000, valorMaximoDia = 30000, minutosGracia = 10, cupos = 3 };
        (await _http.PutAsJsonAsync("/api/tarifas/Carro", tarifa)).EnsureSuccessStatusCode();

        var respuestas = await Task.WhenAll(Enumerable.Range(100, 10).Select(i => Ingresar($"ABC{i}")));

        Assert.Equal(3, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("""{"placa":"A","tipo":"Carro"}""")]
    [InlineData("""{"placa":"ABC123"}""")]
    [InlineData("""{"placa":"ABC123","tipo":"Avion"}""")]
    [InlineData("no es json")]
    public async Task Datos_invalidos_responden_400(string json)
    {
        var respuesta = await _http.PostAsync("/api/tickets",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(problema.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task Tarifa_incompleta_responde_400() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _http.PutAsJsonAsync("/api/tarifas/Moto", new { valorHora = 1 })).StatusCode);

    [Theory]
    [InlineData("/")]
    [InlineData("/health")]
    public async Task La_pagina_y_el_estado_responden(string ruta) =>
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(ruta)).StatusCode);

    private Task<HttpResponseMessage> Ingresar(string placa) =>
        _http.PostAsJsonAsync("/api/tickets", new { placa, tipo = "Carro" });

    private async Task<int> Ocupados()
    {
        var cupos = await _http.GetFromJsonAsync<JsonElement>("/api/cupos");
        return cupos.EnumerateArray().Sum(c => c.GetProperty("ocupados").GetInt32());
    }

    public void Dispose()
    {
        _app.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_ruta);
    }

    private sealed class Reloj : TimeProvider
    {
        private DateTimeOffset _ahora = new(2026, 1, 15, 13, 0, 0, TimeSpan.Zero); // 8:00 en Colombia
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), null, null);
        public override DateTimeOffset GetUtcNow() => _ahora;
        public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
    }
}
