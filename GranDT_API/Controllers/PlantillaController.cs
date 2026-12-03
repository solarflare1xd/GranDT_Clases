using GranDT_Clases;
using GranDT_api.Contracts.Requests;
using GranDT_api.Contracts.Responses;
using GranDT_Clases.Services;
using Microsoft.AspNetCore.Mvc;

namespace GranDT_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlantillaController : ControllerBase
{
    private readonly PlantillaService service;

    public PlantillaController(PlantillaService service)
    {
        this.service = service;
    }

    [HttpGet]
    public ActionResult<List<Plantilla>> ObtenerTodos()
    {
        return Ok(service.ObtenerTodos());
    }

    [HttpGet("{id:int}")]
    public ActionResult<Plantilla> ObtenerPorId(int id)
    {
        var plantilla = service.ObtenerPorId(id);

        if (plantilla == null)
            return ApiErrors.ToNotFoundActionResult("No se encontró la plantilla.");

        return Ok(plantilla);
    }

    [HttpGet("/api/plantillas/{id:int}/puntaje")]
    public IActionResult ObtenerPuntajeFecha(int id, [FromQuery] int fecha)
    {
        try
        {
            var puntaje = service.ObtenerPuntajeFecha(id, fecha);
            return puntaje == null
                ? ApiErrors.ToNotFoundActionResult("No se encontró la plantilla.")
                : Ok(new PuntajePlantillaResponse { IdPlantilla = id, Fecha = fecha, Puntaje = puntaje.Value });
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }

    [HttpGet("/api/plantillas/{id:int}/validacion")]
    public IActionResult ValidarPlantilla(int id)
    {
        var errores = service.ObtenerErroresValidacion(id);
        if (errores == null)
            return ApiErrors.ToNotFoundActionResult("No se encontró la plantilla.");

        return Ok(new ValidacionPlantillaResponse
        {
            IdPlantilla = id,
            EsValida = errores.Count == 0,
            Errores = errores
        });
    }

    [HttpGet("usuario/{email}")]
    public ActionResult<List<Plantilla>> ObtenerPorUsuario(string email)
    {
        var plantillas = service.ObtenerTodasDeUsuario(email);

        if (plantillas == null)
            return ApiErrors.ToNotFoundActionResult("No se encontró el usuario.");

        return Ok(plantillas);
    }

    [HttpPost]
    public IActionResult Agregar(CrearPlantillaRequest request)
    {
        try
        {
            var nuevaPlantilla = service.CrearCompleta(
                request.Presupuesto,
                request.Titulares ?? new List<int>(),
                request.Suplentes ?? new List<int>());
            return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevaPlantilla.IdPlantilla }, nuevaPlantilla);
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }

    [HttpGet("/api/usuarios/{id}/plantillas")]
    public IActionResult ObtenerPlantillasDeUsuario(string id)
    {
        try
        {
            var plantillas = service.ObtenerTodasDeUsuario(id);
            if (plantillas == null)
                throw new ApiErrors.PrimaryKeyNotFoundException("No se encontró el usuario.");

            return Ok(plantillas);
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }

    [HttpPost("/api/usuarios/{id}/plantillas")]
    public IActionResult CrearParaUsuario(string id, CrearPlantillaRequest request)
    {
        try
        {
            var nuevaPlantilla = service.CrearCompletaParaUsuario(
                id,
                request.Presupuesto,
                request.Titulares ?? new List<int>(),
                request.Suplentes ?? new List<int>());
            if (nuevaPlantilla == null)
                return ApiErrors.ToNotFoundActionResult("No se encontró el usuario.");

            return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevaPlantilla.IdPlantilla }, nuevaPlantilla);
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }

    [HttpDelete("{id:int}")]
    public IActionResult Eliminar(int id)
    {
        try
        {
            if (!service.Eliminar(id))
                return ApiErrors.ToNotFoundActionResult("No se encontró la plantilla.");

            return NoContent();
        }
        catch (Exception error) when (ApiErrors.IsKnown(error))
        {
            return ApiErrors.ToActionResult(error);
        }
    }
}