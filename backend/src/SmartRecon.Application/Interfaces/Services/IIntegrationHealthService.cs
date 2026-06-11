using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface IIntegrationHealthService
{
    Task<IEnumerable<IntegrationHealthDto>> GetAllHealthAsync();
    Task RefreshHealthAsync();
}
