using Microsoft.AspNetCore.Mvc;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Api.Controladores;

[ApiController, Route("api/clientes")]
[ProducesResponseType<ProblemDetails>(500)]
public class ClientesController(ServicioCliente servicio) : ControllerBase
{
    /// <summary>Lista los registros de clientes.</summary>
    [HttpGet]
    [ProducesResponseType<List<Cliente>>(200)]
    public Task<List<Cliente>> Listar() => servicio.ListarAsync();

    /// <summary>Consulta por identificador.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Cliente>(200)]
    [ProducesResponseType(404)]
    public Task<Cliente> Consultar(int id) => servicio.ObtenerAsync(id);

    /// <summary>Agrega un registro al catálogo.</summary>
    [HttpPost]
    [ProducesResponseType<Cliente>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<Cliente>> Crear(DatosCliente entrada)
    {
        var registro = await servicio.CrearAsync(entrada);
        return CreatedAtAction(nameof(Consultar), new { registro.Id }, registro);
    }

    /// <summary>Actualiza los datos del registro.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Actualizar(int id, DatosCliente entrada)
    {
        await servicio.ActualizarAsync(id, entrada);
        return NoContent();
    }

    /// <summary>Elimina el registro si ninguna póliza lo utiliza.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Eliminar(int id)
    {
        await servicio.EliminarAsync(id);
        return NoContent();
    }
}
