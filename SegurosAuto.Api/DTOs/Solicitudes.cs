using System.ComponentModel.DataAnnotations;

namespace SegurosAuto.Api.DTOs;

public class DatosCliente
{
    [Required, MaxLength(120)]
    public required string Nombre { get; set; }
    /// <summary>Cédula nicaragüense con o sin guiones, o RUC de 14 caracteres.</summary>
    /// <example>001-150595-9999K</example>
    [Required(ErrorMessage = "Campo: Ingrese la cédula o el RUC."), IdentificacionNicaraguense]
    public required string Identificacion { get; set; }
    [Required, MaxLength(254), EmailAddress(ErrorMessage = "Campo: Correo electrónico inválido.")]
    public required string Correo { get; set; }
}

public class DatosCobertura
{
    [Required, MaxLength(100)]
    public required string Nombre { get; set; }
    /// <summary>Importe que aporta la cobertura a la prima, en USD.</summary>
    [Importe]
    public decimal MontoCobertura { get; set; }
}

public class DatosVehiculo
{
    [Required, MaxLength(20)]
    public required string Placa { get; set; }
    [Required, MaxLength(60)]
    public required string Marca { get; set; }
    [Required, MaxLength(60)]
    public required string Modelo { get; set; }
    /// <summary>Año del vehículo, desde 1886 hasta el año siguiente al actual.</summary>
    [AnioVehiculo]
    public int Anio { get; set; }
    /// <summary>Valor comercial del vehículo en USD.</summary>
    [Importe]
    public decimal ValorComercial { get; set; }
}

public class AnioVehiculoAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? valor, ValidationContext contexto)
    {
        var maximo = DateTime.UtcNow.Year + 1;
        return valor is int anio && anio >= 1886 && anio <= maximo
            ? ValidationResult.Success
            : new ValidationResult($"Campo: El año del vehículo debe estar entre 1886 y {maximo}.");
    }
}

public class SolicitudEmision
{
    [Range(1, int.MaxValue)]
    public int ClienteId { get; set; }
    [Required]
    public required DatosVehiculo Vehiculo { get; set; }
    [Required, MinLength(1, ErrorMessage = "Campo: Seleccione al menos una cobertura.")]
    public required int[] CoberturaIds { get; set; }
}

public class ImporteAttribute() : ValidationAttribute("Campo: Use un importe positivo con hasta 12 enteros y dos decimales.")
{
    public override bool IsValid(object? valor) =>
        valor is decimal monto && monto is > 0 and <= 999999999999.99m && decimal.Round(monto, 2) == monto;
}
