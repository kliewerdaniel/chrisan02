using Microsoft.AspNetCore.Mvc;
using ChrisCompanion.Models;
using ChrisCompanion.Services;

namespace ChrisCompanion.Controllers;

[ApiController]
[Route("[controller]")]
public class PersonaController : ControllerBase
{
    private readonly IPersonaService _personaService;

    public PersonaController(IPersonaService personaService)
    {
        _personaService = personaService;
    }

    [HttpGet]
    public IActionResult GetPersona()
    {
        var persona = _personaService.GetPersona();
        return Ok(persona);
    }

    [HttpPut]
    public async Task<IActionResult> UpdatePersona([FromBody] PersonaUpdate update)
    {
        await _personaService.SavePersonaAsync(update.Persona);
        return Ok(new { status = "ok" });
    }
}
