using SmartRecon.Domain.Entities;

namespace SmartRecon.Application.Interfaces.Repositories;

public interface IIntegrationHealthRepository : IBaseRepository<IntegrationHealth>
{
    Task<IntegrationHealth?> GetByChannelAsync(string channel);
    Task<IntegrationHealth> UpsertAsync(IntegrationHealth health);
}
