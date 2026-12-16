using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SegurosAuto.Pruebas;

public class PruebasApi
{
    [Fact]
    public async Task EmisionSinCoberturas_DevuelveSolicitudInvalida()
    {
        using var servidor = new WebApplicationFactory<Program>();
        using var cliente = servidor.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/polizas/emitir", new
        {
            clienteId = 1,
            vehiculo = new { placa = "M123456", marca = "Toyota", modelo = "Yaris", anio = 2020, valorComercial = 15000 },
            coberturaIds = Array.Empty<int>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }
}
