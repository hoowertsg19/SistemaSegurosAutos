using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Pruebas;

public class PruebasPrima
{
    [Fact]
    public void CalcularPrima_SumaImportesSinPerderCentavos()
    {
        Cobertura[] coberturas = [
            new() { Nombre = "Robo", MontoCobertura = 150.10m },
            new() { Nombre = "Choque", MontoCobertura = 200.20m }
        ];
        Assert.Equal(350.30m, ServicioPoliza.CalcularPrima(coberturas));
    }
}
