using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Burse.Domain.Entities;

namespace Burse.Application.Services;

public class TraderService : ITraderService
{
    private readonly IExchangeStore _store;

    public TraderService(IExchangeStore store)
    {
        _store = store;
    }

    public IReadOnlyList<TraderSummaryDto> GetTraderSummaries()
    {
        return _store.GetTraders()
            .Select(t => new TraderSummaryDto(t.Id, t.Name))
            .ToList();
    }

    public TraderDetailsDto? GetTraderDetails(string traderId)
    {
        var trader = _store.GetTrader(traderId);
        if (trader is null)
        {
            return null;
        }

        var sharesById = _store.GetShares().ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
        var holdings = _store.GetHoldings(traderId)
            .Select(h => MapHolding(h, sharesById))
            .ToList();

        var openOrders = _store.GetOrders(traderId: traderId, openOnly: true)
            .Select(MarketService.MapOrder)
            .ToList();

        return new TraderDetailsDto(
            trader.Id,
            trader.Name,
            trader.Money,
            holdings,
            openOrders);
    }

    public IReadOnlyList<TradeDto> GetRecentTrades(string traderId, int count = 8)
    {
        _ = _store.GetTrader(traderId)
            ?? throw new KeyNotFoundException($"Trader '{traderId}' was not found.");

        return _store.GetTrades(traderId: traderId, limit: count)
            .Select(MarketService.MapTrade)
            .ToList();
    }

    private static HoldingDto MapHolding(Holding holding, IReadOnlyDictionary<string, Share> sharesById)
    {
        var shareName = sharesById.TryGetValue(holding.ShareId, out var share) ? share.Name : holding.ShareId;
        var currentPrice = share?.CurrentPrice ?? 0m;
        return new HoldingDto(
            holding.TraderId,
            holding.ShareId,
            shareName,
            holding.Quantity,
            currentPrice,
            currentPrice * holding.Quantity);
    }
}
