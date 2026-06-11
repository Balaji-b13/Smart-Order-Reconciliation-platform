using SmartRecon.Domain.Entities;

namespace SmartRecon.Application.Interfaces.Repositories;

public interface IOrderRepository : IBaseRepository<Order>
{
    Task<IEnumerable<Order>> GetByChannelAsync(string channel);
    Task<Order?> GetByExternalIdAndChannelAsync(string externalOrderId, string channel);
    Task<IEnumerable<Order>> GetAllWithIssuesAsync();
    Task<bool> ExistsAsync(string externalOrderId, string channel);
    Task DeleteAllAsync();
}
