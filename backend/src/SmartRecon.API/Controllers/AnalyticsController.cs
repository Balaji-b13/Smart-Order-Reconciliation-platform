using Microsoft.AspNetCore.Mvc;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.API.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;

    public AnalyticsController(IAnalyticsService analyticsService) => _analyticsService = analyticsService;

    [HttpGet("issues")]
    public async Task<IActionResult> GetIssueAnalytics()
    {
        var data = await _analyticsService.GetIssueAnalyticsAsync();
        return Ok(data);
    }

    [HttpGet("channels")]
    public async Task<IActionResult> GetChannelAnalytics()
    {
        var data = await _analyticsService.GetChannelAnalyticsAsync();
        return Ok(data);
    }
}
