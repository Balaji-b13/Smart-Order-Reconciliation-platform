using Microsoft.AspNetCore.Mvc;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.API.Controllers;

[ApiController]
[Route("api/integrations")]
public class IntegrationsController : ControllerBase
{
    private readonly IIntegrationHealthService _healthService;

    public IntegrationsController(IIntegrationHealthService healthService) => _healthService = healthService;

    [HttpGet("health")]
    public async Task<IActionResult> GetHealth()
    {
        var data = await _healthService.GetAllHealthAsync();
        return Ok(data);
    }

    [HttpPost("health/refresh")]
    public async Task<IActionResult> RefreshHealth()
    {
        await _healthService.RefreshHealthAsync();
        return Ok(new { message = "Health records refreshed" });
    }
}
