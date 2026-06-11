using SmartRecon.Domain.Entities;

namespace SmartRecon.Application.Interfaces.Repositories;

public interface ISyncLogRepository : IBaseRepository<SyncLog>
{
    Task<IEnumerable<SyncLog>> GetRecentAsync(int count = 50);
    Task<IEnumerable<SyncLog>> GetByChannelAsync(string channel);
    Task<SyncLog?> GetLastByChannelAsync(string channel);
}
