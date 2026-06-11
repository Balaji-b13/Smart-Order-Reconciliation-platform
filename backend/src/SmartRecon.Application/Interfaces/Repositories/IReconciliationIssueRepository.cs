using SmartRecon.Domain.Entities;

namespace SmartRecon.Application.Interfaces.Repositories;

public interface IReconciliationIssueRepository : IBaseRepository<ReconciliationIssue>
{
    Task<IEnumerable<ReconciliationIssue>> GetByStatusAsync(string status);
    Task<IEnumerable<ReconciliationIssue>> GetByIssueTypeAsync(string issueType);
    Task<IEnumerable<ReconciliationIssue>> GetPagedAsync(int page, int pageSize, string? issueType = null, string? status = null);
    Task<int> GetTotalCountAsync(string? issueType = null, string? status = null);
    Task DeleteAllAsync();
}
