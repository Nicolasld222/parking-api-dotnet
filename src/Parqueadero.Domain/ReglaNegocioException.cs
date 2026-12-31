namespace Parqueadero.Domain;

public enum TipoError
{
    DatosInvalidos,
    NoEncontrado,
    Conflicto
}

/// <summary>Error esperado cuyo mensaje se le puede mostrar al usuario.</summary>
public class ReglaNegocioException(TipoError tipo, string mensaje) : Exception(mensaje)
{
    public TipoError Tipo { get; } = tipo;
}
