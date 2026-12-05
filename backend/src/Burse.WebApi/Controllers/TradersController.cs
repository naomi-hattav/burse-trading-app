using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/traders")]
public sealed class TradersController : ControllerBase
{
    private readonly ITraderService _traderService;

    public TradersController(ITraderService traderService)
    {
        _traderService = traderService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TraderDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<TraderDto>> GetTraders()
    {
        return Ok(_traderService.GetTraders());
    }

    [HttpGet("{traderId}")]
    [ProducesResponseType(typeof(TraderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TraderDto> GetTrader(string traderId)
    {
        var trader = _traderService.GetTrader(traderId);
        if (trader is null)
        {
            return NotFound(new { message = $"Trader '{traderId}' was not found." });
        }

        return Ok(trader);
    }

    [HttpGet("{traderId}/holdings")]
    [ProducesResponseType(typeof(IReadOnlyList<HoldingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<HoldingDto>> GetHoldings(string traderId)
    {
        return Ok(_traderService.GetHoldings(traderId));
    }

    [HttpGet("{traderId}/orders")]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<OrderDto>> GetOrders(string traderId)
    {
        return Ok(_traderService.GetOrders(traderId));
    }
}
