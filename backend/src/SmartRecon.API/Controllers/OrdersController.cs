using Microsoft.AspNetCore.Mvc;
using SmartRecon.Application.Interfaces.Services;

namespace SmartRecon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService) => _orderService = orderService;

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] string? channel = null)
    {
        var result = await _orderService.GetAllOrdersAsync(channel);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order is null) return NotFound(new { message = $"Order {id} not found" });
        return Ok(order);
    }
}
