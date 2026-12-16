namespace SegurosAuto.Api.Modelos;

public class PolizaCobertura
{
    public int PolizaId { get; set; }
    public int CoberturaId { get; set; }
    public required string NombreAplicado { get; set; }
    public decimal MontoAplicado { get; set; }
}
