using Microsoft.AspNetCore.Mvc;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly ISyncService _syncService;

    public SyncController(ISyncService syncService) => _syncService = syncService;

    [HttpPost]
    public async Task<IActionResult> RunSync([FromBody] SyncRequestDto? request = null)
    {
        if (!string.IsNullOrEmpty(request?.Channel))
        {
            var log = await _syncService.SyncChannelAsync(request.Channel);
            return Ok(log);
        }

        var result = await _syncService.SyncAllChannelsAsync();
        return Ok(result);
    }

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] int count = 50)
    {
        var logs = await _syncService.GetSyncLogsAsync(count);
        return Ok(logs);
    }

    [HttpPost("retry/{id:guid}")]
    public async Task<IActionResult> RetrySyncById(Guid id)
    {
        var log = await _syncService.RetrySyncAsync(id);
        return Ok(log);
    }
}
