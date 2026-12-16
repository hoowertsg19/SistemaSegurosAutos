namespace SegurosAuto.Api.Modelos;

public class Cliente
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    public required string Identificacion { get; set; }
    public required string Correo { get; set; }
}
