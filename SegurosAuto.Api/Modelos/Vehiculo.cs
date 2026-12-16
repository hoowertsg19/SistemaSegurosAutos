namespace SegurosAuto.Api.Modelos;

public class Vehiculo
{
    public int Id { get; set; }
    public required string Placa { get; set; }
    public required string Marca { get; set; }
    public required string Modelo { get; set; }
    public int Anio { get; set; }
    public decimal ValorComercial { get; set; }
}
