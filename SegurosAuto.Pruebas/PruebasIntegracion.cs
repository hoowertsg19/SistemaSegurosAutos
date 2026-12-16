using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Pruebas;

public class PruebasIntegracion(ServidorPruebas servidor) : IClassFixture<ServidorPruebas>
{
    private const string emitir = "/api/polizas/emitir";
    private static object Solicitud(int clienteId, int[] ids, decimal valor = 15000, int anio = 2020) => new
    {
        clienteId,
        vehiculo = new { placa = "M123456", marca = "Toyota", modelo = "Yaris", anio, valorComercial = valor },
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

    [Theory]
    [InlineData(1885, HttpStatusCode.BadRequest)]
    [InlineData(1886, HttpStatusCode.Created)]
    [InlineData(9999, HttpStatusCode.BadRequest)]
    public async Task Emision_ValidaAnioVehiculo(int anio, HttpStatusCode esperado)
    {
        using var api = servidor.CreateClient();
        var respuesta = await api.PostAsJsonAsync(emitir, Solicitud(1, [1], anio: anio));
        Assert.Equal(esperado, respuesta.StatusCode);
    }

    [Fact]
    public async Task Emision_AdmiteComoMaximoElModeloDelProximoAnio()
    {
        using var api = servidor.CreateClient();
        var maximo = DateTime.UtcNow.Year + 1;
        var valido = await api.PostAsJsonAsync(emitir, Solicitud(1, [1], anio: maximo));
        Assert.Equal(HttpStatusCode.Created, valido.StatusCode);

        var antes = await api.GetStringAsync("/api/polizas");
        var invalido = await api.PostAsJsonAsync(emitir, Solicitud(1, [1], anio: maximo + 1));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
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
            ? new { nombre, identificacion = "J0001234567890", correo = "prueba@example.org" }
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

    [Theory]
    [InlineData("clientes", "Cliente")]
    [InlineData("coberturas", "Cobertura")]
    [InlineData("polizas", "Poliza")]
    public async Task Swagger_DescribeResultadosDeConsultaPorId(string recurso, string modelo)
    {
        using var api = servidor.CreateClient();
        var documento = await api.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var respuestas = documento.GetProperty("paths").GetProperty($"/api/{recurso}/{{id}}")
            .GetProperty("get").GetProperty("responses");
        Assert.True(respuestas.TryGetProperty("404", out _));
        var esquema = respuestas.GetProperty("200").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema");
        Assert.Equal($"#/components/schemas/{modelo}", esquema.GetProperty("$ref").GetString());
    }

    [Fact]
    public async Task Documentacion_IncluyeEmision()
    {
        using var api = servidor.CreateClient();
        Assert.Contains(emitir, await api.GetStringAsync("/swagger/v1/swagger.json"));
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetAsync("/api/polizas/99999")).StatusCode);
    }
}
