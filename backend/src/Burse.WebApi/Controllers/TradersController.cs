using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/traders")]
public class TradersController : ControllerBase
{
    private readonly ITraderService _traderService;

    public TradersController(ITraderService traderService)
    {
        _traderService = traderService;
    }

    /// <summary>
    /// Gets all traders (id and name).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TraderSummaryDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<TraderSummaryDto>> GetTraders()
    {
        return Ok(_traderService.GetTraderSummaries());
    }

    /// <summary>
    /// Gets a trader by id including open orders, holdings, and current cash.
    /// </summary>
    [HttpGet("{traderId}")]
    [ProducesResponseType(typeof(TraderDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TraderDetailsDto> GetTraderById(string traderId)
    {
        var trader = _traderService.GetTraderDetails(traderId);
        if (trader is null)
        {
            return NotFound(new { message = $"Trader '{traderId}' was not found." });
        }

        return Ok(trader);
    }

    /// <summary>
    /// Gets the last 8 trades executed by a trader.
    /// </summary>
    [HttpGet("{traderId}/trades")]
    [ProducesResponseType(typeof(IReadOnlyList<TradeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<TradeDto>> GetTraderTrades(string traderId)
    {
        return Ok(_traderService.GetRecentTrades(traderId, 8));
    }
}
