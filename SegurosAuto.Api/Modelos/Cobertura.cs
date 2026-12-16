namespace SegurosAuto.Api.Modelos;

public class Cobertura
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    /// <summary>Importe vigente de la cobertura en USD.</summary>
    public decimal MontoCobertura { get; set; }
}
