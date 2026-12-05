using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/market")]
public sealed class MarketController : ControllerBase
{
    private readonly IMarketService _marketService;

    public MarketController(IMarketService marketService)
    {
        _marketService = marketService;
    }

    [HttpGet("shares")]
    [ProducesResponseType(typeof(IReadOnlyList<ShareDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ShareDto>> GetShares()
    {
        return Ok(_marketService.GetShares());
    }

    [HttpGet("shares/{shareId}")]
    [ProducesResponseType(typeof(ShareDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<ShareDto> GetShare(string shareId)
    {
        var share = _marketService.GetShare(shareId);
        if (share is null)
        {
            return NotFound(new { message = $"Share '{shareId}' was not found." });
        }

        return Ok(share);
    }

    [HttpGet("order-book")]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<OrderDto>> GetOrderBook([FromQuery] string? shareId = null)
    {
        return Ok(_marketService.GetOrderBook(shareId));
    }

    [HttpGet("trades")]
    [ProducesResponseType(typeof(IReadOnlyList<TradeDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<TradeDto>> GetTrades([FromQuery] string? shareId = null)
    {
        return Ok(_marketService.GetTrades(shareId));
    }
}
