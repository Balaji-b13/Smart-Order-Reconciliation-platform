using Microsoft.EntityFrameworkCore;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Domain.Entities;
using SmartRecon.Infrastructure.Data;

namespace SmartRecon.Infrastructure.Repositories;

public class SyncLogRepository : BaseRepository<SyncLog>, ISyncLogRepository
{
    public SyncLogRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<SyncLog>> GetRecentAsync(int count = 50) =>
        await _dbSet.OrderByDescending(s => s.CreatedAt).Take(count).ToListAsync();

    public async Task<IEnumerable<SyncLog>> GetByChannelAsync(string channel) =>
        await _dbSet.Where(s => s.Channel == channel).OrderByDescending(s => s.CreatedAt).ToListAsync();

    public async Task<SyncLog?> GetLastByChannelAsync(string channel) =>
        await _dbSet.Where(s => s.Channel == channel).OrderByDescending(s => s.CreatedAt).FirstOrDefaultAsync();
}
