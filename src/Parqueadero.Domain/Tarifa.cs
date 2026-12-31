namespace Parqueadero.Domain;

/// <summary>Precio y capacidad para un tipo de vehículo.</summary>
public class Tarifa
{
    public TipoVehiculo Tipo { get; init; }
    public decimal ValorHora { get; private set; }
    public decimal ValorMaximoDia { get; private set; }
    public int MinutosGracia { get; private set; }
    public int Cupos { get; private set; }

    private Tarifa() { }

    public Tarifa(TipoVehiculo tipo, decimal valorHora, decimal valorMaximoDia, int minutosGracia, int cupos)
    {
        Tipo = tipo;
        Actualizar(valorHora, valorMaximoDia, minutosGracia, cupos);
    }

    public void Actualizar(decimal valorHora, decimal valorMaximoDia, int minutosGracia, int cupos)
    {
        if (valorHora < 0)
            throw Invalido("El valor por hora no puede ser negativo.");
        if (valorMaximoDia < valorHora)
            throw Invalido("El valor máximo por día no puede ser menor que el valor por hora.");
        if (minutosGracia is < 0 or > 60)
            throw Invalido("Los minutos de gracia deben estar entre 0 y 60.");
        if (cupos is < 0 or > 10_000)
            throw Invalido("Los cupos deben estar entre 0 y 10000.");

        ValorHora = valorHora;
        ValorMaximoDia = valorMaximoDia;
        MinutosGracia = minutosGracia;
        Cupos = cupos;
    }

    private static ReglaNegocioException Invalido(string mensaje) => new(TipoError.DatosInvalidos, mensaje);
}
