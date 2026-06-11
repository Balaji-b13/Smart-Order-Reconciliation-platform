using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface IReconciliationService
{
    Task<ReconciliationResultDto> RunReconciliationAsync();
    Task<ReconciliationIssueListDto> GetIssuesAsync(int page, int pageSize, string? issueType = null, string? status = null);
    Task<ReconciliationIssueDto?> GetIssueByIdAsync(Guid id);
    Task<ReconciliationIssueDto?> UpdateIssueStatusAsync(Guid id, string status);
}
