using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Parqueadero.Domain;

namespace Parqueadero.Api.Persistencia;

public class ParqueaderoDbContext(DbContextOptions<ParqueaderoDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<TipoVehiculo>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<DateTime>().HaveConversion<UtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Tarifa>().HasKey(t => t.Tipo);

        builder.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Placa).HasMaxLength(10);
            // La base de datos garantiza un solo ticket abierto por placa.
            ticket.HasIndex(t => t.Placa).IsUnique().HasFilter("\"SalidaUtc\" IS NULL");
            ticket.HasIndex(t => t.SalidaUtc);
        });
    }

    // SQLite no guarda la zona horaria; sin esto las fechas saldrían en el JSON sin la "Z".
    private class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
