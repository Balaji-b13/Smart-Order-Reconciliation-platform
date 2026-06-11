using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardDataAsync();
}
