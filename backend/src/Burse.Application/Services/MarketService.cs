using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Burse.Domain.Entities;

namespace Burse.Application.Services;

public sealed class MarketService : IMarketService
{
    private readonly IExchangeStore _store;

    public MarketService(IExchangeStore store)
    {
        _store = store;
    }

    public IReadOnlyList<ShareDto> GetShares()
    {
        return _store.GetShares()
            .Select(MapShare)
            .ToList();
    }

    public ShareDto? GetShare(string shareId)
    {
        var share = _store.GetShare(shareId);
        return share is null ? null : MapShare(share);
    }

    public IReadOnlyList<OrderDto> GetOrderBook(string? shareId = null)
    {
        return _store.GetOrders(shareId)
            .Select(MapOrder)
            .ToList();
    }

    public IReadOnlyList<TradeDto> GetTrades(string? shareId = null)
    {
        return _store.GetTrades(shareId)
            .Select(MapTrade)
            .ToList();
    }

    internal static ShareDto MapShare(Share share) =>
        new(share.Id, share.Name, share.CurrentPrice, share.TotalAmount);

    internal static OrderDto MapOrder(Order order) =>
        new(
            order.Id,
            order.TraderId,
            order.ShareId,
            order.Side.ToString(),
            order.Quantity,
            order.RemainingQuantity,
            order.Price,
            order.Status.ToString(),
            order.CreatedAt);

    internal static TradeDto MapTrade(Trade trade) =>
        new(
            trade.Id,
            trade.BuyOrderId,
            trade.SellOrderId,
            trade.ShareId,
            trade.BuyerTraderId,
            trade.SellerTraderId,
            trade.Quantity,
            trade.Price,
            trade.TotalValue,
            trade.ExecutedAt);
}
