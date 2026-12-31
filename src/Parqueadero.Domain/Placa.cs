namespace Parqueadero.Domain;

public static class Placa
{
    /// <summary>
    /// Deja la placa en mayúsculas y sin espacios ni guiones ("abc-123" → "ABC123").
    /// Para bicicletas sirve cualquier identificador, por ejemplo el número de ficha.
    /// </summary>
    public static string Normalizar(string? texto)
    {
        var placa = (texto ?? "").Replace(" ", "").Replace("-", "").ToUpperInvariant();

        if (placa.Length is < 3 or > 10 || !placa.All(char.IsAsciiLetterOrDigit))
            throw new ReglaNegocioException(TipoError.DatosInvalidos,
                "La placa debe tener entre 3 y 10 letras o números.");

        return placa;
    }
}
