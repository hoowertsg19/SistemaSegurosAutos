namespace SegurosAuto.Api.Modelos;

public class Cobertura
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    public decimal MontoCobertura { get; set; }
}
