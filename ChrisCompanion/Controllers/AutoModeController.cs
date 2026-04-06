using Microsoft.AspNetCore.Mvc;
using ChrisCompanion.Models;
using ChrisCompanion.Services;

namespace ChrisCompanion.Controllers;

[ApiController]
[Route("auto-mode")]
public class AutoModeController : ControllerBase
{
    private readonly IAutoModeService _autoModeService;

    public AutoModeController(IAutoModeService autoModeService)
    {
        _autoModeService = autoModeService;
    }

    [HttpPost]
    public IActionResult SetAutoMode([FromBody] AutoModeRequest request)
    {
        _autoModeService.SetEnabled(request.Enabled);
        return Ok(new { enabled = request.Enabled });
    }

    [HttpGet("poll")]
    public async Task<IActionResult> Poll()
    {
        var response = await _autoModeService.PollAsync();
        return Ok(response);
    }
}
