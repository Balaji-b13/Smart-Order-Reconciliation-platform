using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface IOrderService
{
    Task<OrderListDto> GetAllOrdersAsync(string? channel = null);
    Task<OrderDto?> GetOrderByIdAsync(Guid id);
}
