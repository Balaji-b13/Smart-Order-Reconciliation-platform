using Microsoft.EntityFrameworkCore;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Domain.Entities;
using SmartRecon.Infrastructure.Data;

namespace SmartRecon.Infrastructure.Repositories;

public class ReconciliationIssueRepository : BaseRepository<ReconciliationIssue>, IReconciliationIssueRepository
{
    public ReconciliationIssueRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<ReconciliationIssue>> GetByStatusAsync(string status) =>
        await _dbSet.Where(i => i.Status == status).Include(i => i.Order).OrderByDescending(i => i.CreatedAt).ToListAsync();

    public async Task<IEnumerable<ReconciliationIssue>> GetByIssueTypeAsync(string issueType) =>
        await _dbSet.Where(i => i.IssueType == issueType).Include(i => i.Order).OrderByDescending(i => i.CreatedAt).ToListAsync();

    public async Task<IEnumerable<ReconciliationIssue>> GetPagedAsync(int page, int pageSize, string? issueType = null, string? status = null)
    {
        var query = _dbSet.Include(i => i.Order).AsQueryable();
        if (!string.IsNullOrEmpty(issueType)) query = query.Where(i => i.IssueType == issueType);
        if (!string.IsNullOrEmpty(status)) query = query.Where(i => i.Status == status);
        return await query.OrderByDescending(i => i.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    }

    public async Task<int> GetTotalCountAsync(string? issueType = null, string? status = null)
    {
        var query = _dbSet.AsQueryable();
        if (!string.IsNullOrEmpty(issueType)) query = query.Where(i => i.IssueType == issueType);
        if (!string.IsNullOrEmpty(status)) query = query.Where(i => i.Status == status);
        return await query.CountAsync();
    }

    public async Task DeleteAllAsync()
    {
        _dbSet.RemoveRange(_dbSet);
        await _context.SaveChangesAsync();
    }
}
