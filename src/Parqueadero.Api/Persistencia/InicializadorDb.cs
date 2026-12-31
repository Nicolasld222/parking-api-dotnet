using Microsoft.EntityFrameworkCore;
using Parqueadero.Domain;

namespace Parqueadero.Api.Persistencia;

public static class InicializadorDb
{
    /// <summary>Crea o actualiza la base de datos y carga las tarifas iniciales que falten.</summary>
    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        await using var scope = servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ParqueaderoDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        var existentes = await db.Tarifas.Select(t => t.Tipo).ToListAsync();
        foreach (var tipo in Enum.GetValues<TipoVehiculo>().Except(existentes))
        {
            var s = config.GetSection($"TarifasIniciales:{tipo}");
            db.Tarifas.Add(new Tarifa(
                tipo,
                s.GetValue<decimal>("ValorHora"),
                s.GetValue<decimal>("ValorMaximoDia"),
                s.GetValue<int>("MinutosGracia"),
                s.GetValue<int>("Cupos")));
        }
        await db.SaveChangesAsync();
    }
}
