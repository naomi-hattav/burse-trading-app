using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly ITradingService _tradingService;

    public OrdersController(ITradingService tradingService)
    {
        _tradingService = tradingService;
    }

    /// <summary>
    /// Places a buy order for a trader.
    /// </summary>
    [HttpPost("buy")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<OrderDto> PlaceBuyOrder([FromBody] PlaceShareOrderRequest request)
    {
        var order = _tradingService.PlaceBuyOrder(request);
        return Created($"/api/market/shares/{order.ShareId}", order);
    }

    /// <summary>
    /// Places a sell order for a trader.
    /// </summary>
    [HttpPost("sell")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<OrderDto> PlaceSellOrder([FromBody] PlaceShareOrderRequest request)
    {
        var order = _tradingService.PlaceSellOrder(request);
        return Created($"/api/market/shares/{order.ShareId}", order);
    }

    /// <summary>
    /// Cancels a buy order owned by the trader.
    /// </summary>
    [HttpDelete("buy/{orderId}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<OrderDto> CancelBuyOrder(string orderId, [FromQuery] string traderId)
    {
        var order = _tradingService.CancelBuyOrder(orderId, traderId);
        return Ok(order);
    }

    /// <summary>
    /// Cancels a sell order owned by the trader.
    /// </summary>
    [HttpDelete("sell/{orderId}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<OrderDto> CancelSellOrder(string orderId, [FromQuery] string traderId)
    {
        var order = _tradingService.CancelSellOrder(orderId, traderId);
        return Ok(order);
    }
}
