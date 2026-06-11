using Microsoft.AspNetCore.Mvc;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReconciliationController : ControllerBase
{
    private readonly IReconciliationService _reconciliationService;

    public ReconciliationController(IReconciliationService reconciliationService) =>
        _reconciliationService = reconciliationService;

    [HttpPost("run")]
    public async Task<IActionResult> RunReconciliation()
    {
        var result = await _reconciliationService.RunReconciliationAsync();
        return Ok(result);
    }

    [HttpGet("issues")]
    public async Task<IActionResult> GetIssues(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? issueType = null,
        [FromQuery] string? status = null)
    {
        var result = await _reconciliationService.GetIssuesAsync(page, pageSize, issueType, status);
        return Ok(result);
    }

    [HttpGet("issues/{id:guid}")]
    public async Task<IActionResult> GetIssue(Guid id)
    {
        var issue = await _reconciliationService.GetIssueByIdAsync(id);
        if (issue is null) return NotFound(new { message = $"Issue {id} not found" });
        return Ok(issue);
    }

    [HttpPut("issues/{id:guid}/status")]
    public async Task<IActionResult> UpdateIssueStatus(Guid id, [FromBody] UpdateIssueStatusDto dto)
    {
        var issue = await _reconciliationService.UpdateIssueStatusAsync(id, dto.Status);
        if (issue is null) return NotFound(new { message = $"Issue {id} not found" });
        return Ok(issue);
    }
}
