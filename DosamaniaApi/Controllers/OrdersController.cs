using Microsoft.AspNetCore.Mvc;
using DosamaniaApi.DTOs;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrdersService _ordersService;

    public OrdersController(IOrdersService ordersService)
    {
        _ordersService = ordersService;
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetAll([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var orders = await _ordersService.GetAllOrdersAsync(status, cancellationToken);
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var order = await _ordersService.GetOrderByIdAsync(id, cancellationToken);
        if (order == null)
        {
            return NotFound();
        }

        return Ok(order);
    }

    [HttpGet("table/{tableId}")]
    public async Task<ActionResult<OrderDto?>> GetActiveByTable(int tableId, CancellationToken cancellationToken)
    {
        var order = await _ordersService.GetActiveOrderByTableAsync(tableId, cancellationToken);
        return Ok(order);
    }

    [HttpGet("takeaway/active")]
    public async Task<ActionResult<OrderDto?>> GetActiveTakeaway(CancellationToken cancellationToken)
    {
        var order = await _ordersService.GetActiveTakeawayOrderAsync(cancellationToken);
        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await _ordersService.CreateOrderAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPost("{orderId}/items")]
    public async Task<ActionResult<OrderDto>> AddItem(int orderId, [FromBody] AddOrderItemRequest request, CancellationToken cancellationToken)
    {
        var result = await _ordersService.AddItemAsync(orderId, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPut("{orderId}/items/{itemId}")]
    public async Task<ActionResult<OrderDto?>> UpdateItem(int orderId, int itemId, [FromBody] UpdateOrderItemRequest request, CancellationToken cancellationToken)
    {
        var result = await _ordersService.UpdateItemAsync(orderId, itemId, request, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpDelete("{orderId}/items/{itemId}")]
    public async Task<ActionResult<OrderDto?>> RemoveItem(int orderId, int itemId, CancellationToken cancellationToken)
    {
        var result = await _ordersService.RemoveItemAsync(orderId, itemId, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPut("{orderId}/complete")]
    public async Task<ActionResult<OrderDto>> CompleteOrder(int orderId, CancellationToken cancellationToken)
    {
        var result = await _ordersService.CompleteOrderAsync(orderId, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound();
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }

    [HttpPost("{orderId}/reopen")]
    public async Task<ActionResult<OrderDto>> ReopenOrder(int orderId, CancellationToken cancellationToken)
    {
        var result = await _ordersService.ReopenOrderAsync(orderId, cancellationToken);
        if (result.IsNotFound)
        {
            return NotFound(result.ErrorMessage);
        }
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Data);
    }
}
