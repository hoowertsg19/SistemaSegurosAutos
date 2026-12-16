using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SegurosAuto.Api.DTOs;

public sealed class IdentificacionNicaraguenseAttribute : ValidationAttribute
{
    public static string Normalizar(string valor) => valor.Trim().Replace("-", "").ToUpperInvariant();

    protected override ValidationResult? IsValid(object? valor, ValidationContext contexto)
    {
        if (valor is not string texto || string.IsNullOrWhiteSpace(texto))
            return ValidationResult.Success; // Required se encarga de los campos vacíos.

        texto = texto.Trim();
        if (Regex.IsMatch(texto, @"\A[JjNnRrEe][0-9]{13}\z"))
            return ValidationResult.Success;

        // El RUC de un nacional con cédula tiene el mismo formato que la cédula.
        if (!Regex.IsMatch(texto, @"\A(?:[0-9]{13}|[0-9]{3}-[0-9]{6}-[0-9]{4})[A-Za-z]\z"))
            return new ValidationResult("Campo: Ingrese una cédula como 001-150595-9999K o un RUC con J, N, R o E y 13 dígitos.");

        var cedula = Normalizar(texto);
        if (cedula.StartsWith("000", StringComparison.Ordinal))
            return new ValidationResult("Campo: El código de municipio no puede ser 000.");

        if (!DateOnly.TryParseExact(cedula.Substring(3, 6), "ddMMyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
            return new ValidationResult("Campo: La fecha de la cédula debe ser válida y seguir el formato DDMMAA.");

        return ValidationResult.Success;
    }
}
