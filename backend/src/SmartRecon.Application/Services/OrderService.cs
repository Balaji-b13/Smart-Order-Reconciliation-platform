using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IOrderRepository orderRepository, IMapper mapper, ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<OrderListDto> GetAllOrdersAsync(string? channel = null)
    {
        var orders = string.IsNullOrEmpty(channel)
            ? await _orderRepository.GetAllWithIssuesAsync()
            : await _orderRepository.GetByChannelAsync(channel);

        var orderList = orders.ToList();
        var dtos = _mapper.Map<List<OrderDto>>(orderList);

        var countByChannel = orderList
            .GroupBy(o => o.Channel)
            .ToDictionary(g => g.Key, g => g.Count());

        return new OrderListDto
        {
            Orders = dtos,
            TotalCount = dtos.Count,
            CountByChannel = countByChannel
        };
    }

    public async Task<OrderDto?> GetOrderByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        return order is null ? null : _mapper.Map<OrderDto>(order);
    }
}
