using Burse.Application.DTOs;

namespace Burse.Application.Interfaces;

public interface IMarketService
{
    IReadOnlyList<ShareDto> GetShares();
    ShareDto? GetShare(string shareId);
    IReadOnlyList<OrderDto> GetOrderBook(string? shareId = null);
    IReadOnlyList<TradeDto> GetTrades(string? shareId = null);
}
