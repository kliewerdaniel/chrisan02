using Microsoft.AspNetCore.Mvc;
using Chris.Models;
using Chris.Services;

namespace Chris.Controllers;

[ApiController]
[Route("[controller]")]
public class MemoryController : ControllerBase
{
    private readonly IMemoryService _memoryService;

    public MemoryController(IMemoryService memoryService)
    {
        _memoryService = memoryService;
    }

    [HttpGet]
    public IActionResult GetMemories()
    {
        var memories = _memoryService.GetMemories();
        return Ok(memories);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateMemories([FromBody] MemoryUpdate update)
    {
        await _memoryService.SaveMemoriesAsync(update.Memories);
        return Ok(new { status = "ok" });
    }

    [HttpDelete]
    public async Task<IActionResult> ClearMemories()
    {
        await _memoryService.ClearMemoriesAsync();
        return Ok(new { status = "ok" });
    }
}
