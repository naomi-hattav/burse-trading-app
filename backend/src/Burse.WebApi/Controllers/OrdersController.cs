using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly ITradingService _tradingService;

    public OrdersController(ITradingService tradingService)
    {
        _tradingService = tradingService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<OrderDto> PlaceOrder([FromBody] PlaceOrderRequest request)
    {
        var order = _tradingService.PlaceOrder(request);
        return Created($"/api/orders/{order.Id}", order);
    }
}
