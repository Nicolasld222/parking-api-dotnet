using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Parqueadero.Api.Persistencia;
using Parqueadero.Api.Endpoints;
using Parqueadero.Api.Servicios;

// Publicada, la app usa la carpeta del ejecutable sin importar desde dónde se abra.
var publicada = File.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html"));
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = publicada ? AppContext.BaseDirectory : null
});

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ParqueaderoService>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddDbContext<ParqueaderoDbContext>((sp, opciones) =>
{
    var ruta = sp.GetRequiredService<IConfiguration>()["BaseDatos:Ruta"] ?? "datos/parqueadero.db";
    ruta = Path.GetFullPath(ruta, sp.GetRequiredService<IHostEnvironment>().ContentRootPath);
    Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
    opciones.UseSqlite(new SqliteConnectionStringBuilder { DataSource = ruta }.ToString());
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthChecks("/health");
app.MapParqueadero();

await InicializadorDb.InicializarAsync(app.Services);
app.Run();

public partial class Program;
