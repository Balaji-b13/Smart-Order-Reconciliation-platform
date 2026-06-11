using Microsoft.EntityFrameworkCore;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Domain.Entities;
using SmartRecon.Infrastructure.Data;

namespace SmartRecon.Infrastructure.Repositories;

public class OrderRepository : BaseRepository<Order>, IOrderRepository
{
    public OrderRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<Order>> GetByChannelAsync(string channel) =>
        await _dbSet.Where(o => o.Channel == channel).OrderByDescending(o => o.SyncedAt).ToListAsync();

    public async Task<Order?> GetByExternalIdAndChannelAsync(string externalOrderId, string channel) =>
        await _dbSet.FirstOrDefaultAsync(o => o.ExternalOrderId == externalOrderId && o.Channel == channel);

    public async Task<IEnumerable<Order>> GetAllWithIssuesAsync() =>
        await _dbSet.Include(o => o.ReconciliationIssues).OrderByDescending(o => o.SyncedAt).ToListAsync();

    public async Task<bool> ExistsAsync(string externalOrderId, string channel) =>
        await _dbSet.AnyAsync(o => o.ExternalOrderId == externalOrderId && o.Channel == channel);

    public async Task DeleteAllAsync()
    {
        _dbSet.RemoveRange(_dbSet);
        await _context.SaveChangesAsync();
    }
}
