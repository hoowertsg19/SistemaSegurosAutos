using Microsoft.AspNetCore.Mvc;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Api.Controladores;

[ApiController, Route("api/polizas")]
[ProducesResponseType<ProblemDetails>(500)]
public class PolizasController(ServicioPoliza servicio) : ControllerBase
{
    /// <summary>Emite una póliza y calcula su prima con las coberturas seleccionadas.</summary>
    /// <remarks>
    /// Con el catálogo inicial, Robo (150 USD) y Choque (200 USD) suman una prima de 350 USD.
    /// El valor comercial del vehículo determina la suma asegurada de 15 000 USD.
    ///
    ///     {
    ///       "clienteId": 1,
    ///       "vehiculo": { "placa": "M123456", "marca": "Toyota", "modelo": "Yaris", "anio": 2020, "valorComercial": 15000 },
    ///       "coberturaIds": [1, 2]
    ///     }
    /// </remarks>
    [HttpPost("emitir")]
    [ProducesResponseType<Poliza>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Poliza>> Emitir(SolicitudEmision solicitud)
    {
        var poliza = await servicio.EmitirAsync(solicitud);
        return CreatedAtAction(nameof(Consultar), new { poliza.Id }, poliza);
    }

    /// <summary>Consulta el vehículo, cliente y coberturas de una emisión por su ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Poliza>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<Poliza>> Consultar(int id) =>
        await servicio.ConsultarAsync(id) ?? throw new ErrorSolicitud(404, "La póliza no existe.");

    /// <summary>Lista las emisiones desde la más reciente.</summary>
    [HttpGet]
    [ProducesResponseType<List<ResumenPoliza>>(200)]
    public Task<List<ResumenPoliza>> Historial() => servicio.HistorialAsync();
}
