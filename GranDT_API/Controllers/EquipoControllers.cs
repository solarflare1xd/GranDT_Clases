using System.Collections.Generic;
using GranDT_Clases;
using GranDT_api.Contracts.Requests;
using GranDT_Clases.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace GranDT_api.Controllers;

[ApiController]
[Route("api/equipos")]
[Route("api/equipo")]
public class EquipoController : ControllerBase
{
    private readonly EquipoService service;

    public EquipoController(EquipoService service)
    {
        this.service = service;
    }

    [HttpGet]
    public ActionResult<List<Equipo>> ObtenerTodos()
    {
        return Ok(service.ObtenerTodos());
    }

    [HttpGet("{nombre}")]
    public ActionResult<Equipo> ObtenerPorNombre(string nombre)
    {
        
        var equipo = service.ObtenerPorNombre(nombre); 

        if (equipo == null)
            return ApiErrors.ToNotFoundActionResult("No se encontró el equipo.");

        return Ok(equipo);
    }

    [HttpPost]
    public IActionResult Agregar(CrearEquipoRequest request)
    {
        try
        {
            var nuevoEquipo = service.Agregar(request.Nombre);

            return CreatedAtAction(nameof(ObtenerPorNombre), new { nombre = nuevoEquipo.Nombre }, nuevoEquipo);
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }

    [HttpDelete("{nombre}")]
    public IActionResult Eliminar(string nombre)
    {
        try
        {
            var eliminado = service.Eliminar(nombre);

            if (!eliminado)
                return ApiErrors.ToNotFoundActionResult("No se encontró el equipo.");

            return NoContent();
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }
}