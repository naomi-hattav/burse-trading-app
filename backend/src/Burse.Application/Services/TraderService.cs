using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Burse.Domain.Entities;

namespace Burse.Application.Services;

public sealed class TraderService : ITraderService
{
    private readonly IExchangeStore _store;

    public TraderService(IExchangeStore store)
    {
        _store = store;
    }

    public IReadOnlyList<TraderDto> GetTraders()
    {
        return _store.GetTraders()
            .Select(MapTrader)
            .ToList();
    }

    public TraderDto? GetTrader(string traderId)
    {
        var trader = _store.GetTrader(traderId);
        return trader is null ? null : MapTrader(trader);
    }

    public IReadOnlyList<HoldingDto> GetHoldings(string traderId)
    {
        var trader = _store.GetTrader(traderId);
        if (trader is null)
        {
            throw new KeyNotFoundException($"Trader '{traderId}' was not found.");
        }

        var sharesById = _store.GetShares().ToDictionary(share => share.Id);
        return _store.GetHoldings(traderId)
            .Select(holding => MapHolding(holding, sharesById))
            .ToList();
    }

    public IReadOnlyList<OrderDto> GetOrders(string traderId)
    {
        var trader = _store.GetTrader(traderId);
        if (trader is null)
        {
            throw new KeyNotFoundException($"Trader '{traderId}' was not found.");
        }

        return _store.GetOrders(traderId: traderId)
            .Select(MarketService.MapOrder)
            .ToList();
    }

    internal static TraderDto MapTrader(Trader trader) =>
        new(trader.Id, trader.Name, trader.Money);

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
