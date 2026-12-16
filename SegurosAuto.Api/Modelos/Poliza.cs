namespace SegurosAuto.Api.Modelos;

public class Poliza
{
    public int Id { get; set; }
    public Guid NumeroPoliza { get; set; } = Guid.NewGuid();
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public int VehiculoId { get; set; }
    public required Vehiculo Vehiculo { get; set; }
    public DateTimeOffset FechaEmision { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Valor asegurado del vehículo en USD.</summary>
    public decimal SumaAsegurada { get; set; }
    /// <summary>Importe total a pagar por la póliza en USD.</summary>
    public decimal PrimaTotal { get; set; }
    public List<PolizaCobertura> Coberturas { get; set; } = [];
}
