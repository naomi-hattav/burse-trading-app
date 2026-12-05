using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Burse.WebApi.Controllers;

[ApiController]
[Route("api/market")]
public class MarketController : ControllerBase
{
    private readonly IMarketService _marketService;

    public MarketController(IMarketService marketService)
    {
        _marketService = marketService;
    }

    /// <summary>
    /// Gets the current state of all shares.
    /// </summary>
    [HttpGet("shares")]
    [ProducesResponseType(typeof(IReadOnlyList<ShareDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ShareDto>> GetShares()
    {
        return Ok(_marketService.GetShares());
    }

    /// <summary>
    /// Gets a share by id including its open orders and the last 10 trades.
    /// </summary>
    [HttpGet("shares/{shareId}")]
    [ProducesResponseType(typeof(ShareDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<ShareDetailsDto> GetShareById(string shareId)
    {
        var share = _marketService.GetShareDetails(shareId);
        if (share is null)
        {
            return NotFound(new { message = $"Share '{shareId}' was not found." });
        }

        return Ok(share);
    }
}
