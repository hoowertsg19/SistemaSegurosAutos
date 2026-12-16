using Microsoft.AspNetCore.Mvc;
using SegurosAuto.Api.DTOs;
using SegurosAuto.Api.Modelos;
using SegurosAuto.Api.Servicios;

namespace SegurosAuto.Api.Controladores;

[ApiController, Route("api/coberturas")]
[ProducesResponseType<ProblemDetails>(500)]
public class CoberturasController(ServicioCobertura servicio) : ControllerBase
{
    /// <summary>Lista los registros de coberturas.</summary>
    [HttpGet]
    [ProducesResponseType<List<Cobertura>>(200)]
    public Task<List<Cobertura>> Listar() => servicio.ListarAsync();

    /// <summary>Consulta por identificador.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<Cobertura>(200)]
    [ProducesResponseType(404)]
    public Task<Cobertura> Consultar(int id) => servicio.ObtenerAsync(id);

    /// <summary>Agrega un registro al catálogo.</summary>
    [HttpPost]
    [ProducesResponseType<Cobertura>(201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<Cobertura>> Crear(DatosCobertura entrada)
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
    public async Task<IActionResult> Actualizar(int id, DatosCobertura entrada)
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
