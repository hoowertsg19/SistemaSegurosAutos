using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Pruebas;

public class PruebasIntegracion(ServidorPruebas servidor) : IClassFixture<ServidorPruebas>
{
    private const string emitir = "/api/polizas/emitir";
    private static object Solicitud(int clienteId, int[] ids, decimal valor = 15000) => new
    {
        clienteId,
        vehiculo = new { placa = "M123456", marca = "Toyota", modelo = "Yaris", anio = 2020, valorComercial = valor },
        coberturaIds = ids,
        primaTotal = 1
    };

    [Fact]
    public async Task Emision_CalculaEnServidorYConservaMontosAlActualizarCatalogo()
    {
        using var api = servidor.CreateClient();
        var nueva = await api.PostAsJsonAsync("/api/coberturas", new { nombre = "Prueba", montoCobertura = 10.35m });
        var id = (await nueva.Content.ReadFromJsonAsync<Cobertura>())!.Id;
        var respuesta = await api.PostAsJsonAsync(emitir, Solicitud(1, [1, id]));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cambio = await api.PutAsJsonAsync($"/api/coberturas/{id}", new { nombre = "Nueva", montoCobertura = 25 });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);

        var detalle = await api.GetFromJsonAsync<Poliza>(respuesta.Headers.Location);
        Assert.Equal(160.35m, detalle!.PrimaTotal);
        Assert.Equal(15000m, detalle.SumaAsegurada);
        Assert.Contains(detalle.Coberturas, c => c.NombreAplicado == "Prueba" && c.MontoAplicado == 10.35m);
        var historial = await api.GetFromJsonAsync<ResumenPoliza[]>("/api/polizas");
        Assert.Contains(historial!, p => p.NumeroPoliza == detalle.NumeroPoliza);
        Assert.Equal(HttpStatusCode.Conflict, (await api.DeleteAsync($"/api/coberturas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await api.DeleteAsync("/api/clientes/1")).StatusCode);
    }

    [Theory]
    [InlineData(1, 1, 100, 400)]
    [InlineData(1, 2, -1, 400)]
    [InlineData(1, 2, 1.123, 400)]
    [InlineData(1, 999, 100, 404)]
    [InlineData(999, 2, 100, 404)]
    public async Task EmisionInvalida_NoModificaHistorial(int cliente, int cobertura, double valor, int estado)
    {
        using var api = servidor.CreateClient();
        var antes = await api.GetStringAsync("/api/polizas");
        var respuesta = await api.PostAsJsonAsync(emitir, Solicitud(cliente, [1, cobertura], (decimal)valor));
        Assert.Equal(estado, (int)respuesta.StatusCode);
        Assert.Equal(antes, await api.GetStringAsync("/api/polizas"));
    }

    [Fact]
    public async Task EmisionesSimultaneas_GeneranNumerosDistintos()
    {
        using var api = servidor.CreateClient();
        var solicitudes = Enumerable.Range(1, 4).Select(async i =>
        {
            var respuesta = await api.PostAsJsonAsync(emitir, Solicitud(1, [2]));
            respuesta.EnsureSuccessStatusCode();
            return (await respuesta.Content.ReadFromJsonAsync<Poliza>())!.NumeroPoliza;
        });
        Assert.Equal(4, (await Task.WhenAll(solicitudes)).Distinct().Count());
    }

    [Theory]
    [InlineData("clientes")]
    [InlineData("coberturas")]
    public async Task Catalogo_PermiteCrearConsultarEditarYEliminar(string catalogo)
    {
        using var api = servidor.CreateClient();
        var ruta = "/api/" + catalogo;
        object Datos(string nombre) => catalogo == "clientes"
            ? new { nombre, identificacion = "ABC", correo = "prueba@example.org" }
            : new { nombre, montoCobertura = 50 };

        var creado = await api.PostAsJsonAsync(ruta, Datos("Temporal"));
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        var enlace = creado.Headers.Location;
        if (catalogo == "clientes")
            Assert.Equal(HttpStatusCode.Conflict, (await api.PostAsJsonAsync(ruta, Datos("Otro"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await api.PutAsJsonAsync(enlace, Datos("Actualizado"))).StatusCode);
        var actual = await api.GetFromJsonAsync<JsonElement>(enlace);
        Assert.Equal("Actualizado", actual.GetProperty("nombre").GetString());
        Assert.Contains("Actualizado", await api.GetStringAsync(ruta));
        Assert.Equal(HttpStatusCode.NoContent, (await api.DeleteAsync(enlace)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync(enlace)).StatusCode);
    }

    [Fact]
    public async Task Documentacion_IncluyeEmision()
    {
        using var api = servidor.CreateClient();
        Assert.Contains(emitir, await api.GetStringAsync("/swagger/v1/swagger.json"));
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync("/api/polizas/99999")).StatusCode);
    }
}
