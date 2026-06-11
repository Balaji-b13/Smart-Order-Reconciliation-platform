using Microsoft.EntityFrameworkCore;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Domain.Entities;
using SmartRecon.Infrastructure.Data;

namespace SmartRecon.Infrastructure.Repositories;

public class IntegrationHealthRepository : BaseRepository<IntegrationHealth>, IIntegrationHealthRepository
{
    public IntegrationHealthRepository(AppDbContext context) : base(context) { }

    public async Task<IntegrationHealth?> GetByChannelAsync(string channel) =>
        await _dbSet.FirstOrDefaultAsync(h => h.Channel == channel);

    public async Task<IntegrationHealth> UpsertAsync(IntegrationHealth health)
    {
        var existing = await GetByChannelAsync(health.Channel);
        if (existing is null)
        {
            await _dbSet.AddAsync(health);
        }
        else
        {
            existing.Status = health.Status;
            existing.ResponseTime = health.ResponseTime;
            existing.FailureCount = health.FailureCount;
            existing.LastChecked = health.LastChecked;
            existing.UpdatedAt = DateTime.UtcNow;
            _dbSet.Update(existing);
        }
        await _context.SaveChangesAsync();
        return existing ?? health;
    }
}
