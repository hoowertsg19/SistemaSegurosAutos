namespace SegurosAuto.Api.Modelos;

public class PolizaCobertura
{
    public int PolizaId { get; set; }
    public int CoberturaId { get; set; }
    public required string NombreAplicado { get; set; }
    /// <summary>Importe de la cobertura en USD al emitir la póliza.</summary>
    public decimal MontoAplicado { get; set; }
}
