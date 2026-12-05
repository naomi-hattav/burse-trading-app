using Burse.Application.DTOs;
using Burse.Application.Interfaces;
using Burse.Domain.Enums;

namespace Burse.Application.Services;

public class TradingService : ITradingService
{
    private readonly IExchangeStore _store;

    public TradingService(IExchangeStore store)
    {
        _store = store;
    }

    public OrderDto PlaceBuyOrder(PlaceShareOrderRequest request)
    {
        return PlaceOrder(request, OrderSide.Buy);
    }

    public OrderDto PlaceSellOrder(PlaceShareOrderRequest request)
    {
        return PlaceOrder(request, OrderSide.Sell);
    }

    public OrderDto CancelBuyOrder(string orderId, string traderId)
    {
        ValidateIds(orderId, traderId);
        var order = _store.CancelOrder(orderId, traderId, OrderSide.Buy);
        return MarketService.MapOrder(order);
    }

    public OrderDto CancelSellOrder(string orderId, string traderId)
    {
        ValidateIds(orderId, traderId);
        var order = _store.CancelOrder(orderId, traderId, OrderSide.Sell);
        return MarketService.MapOrder(order);
    }

    private OrderDto PlaceOrder(PlaceShareOrderRequest request, OrderSide side)
    {
        if (string.IsNullOrWhiteSpace(request.TraderId))
        {
            throw new ArgumentException("Trader id is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.ShareId))
        {
            throw new ArgumentException("Share id is required.", nameof(request));
        }

        if (request.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Quantity must be positive.");
        }

        var share = _store.GetShare(request.ShareId)
            ?? throw new KeyNotFoundException($"Share '{request.ShareId}' was not found.");

        _ = _store.GetTrader(request.TraderId)
            ?? throw new KeyNotFoundException($"Trader '{request.TraderId}' was not found.");

        var limitPrice = request.LimitPrice ?? share.CurrentPrice;
        if (limitPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Limit price must be greater than zero.");
        }

        var order = _store.PlaceOrder(request.TraderId, request.ShareId, side, request.Quantity, limitPrice);
        return MarketService.MapOrder(order);
    }

    private static void ValidateIds(string orderId, string traderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new ArgumentException("Order id is required.", nameof(orderId));
        }

        if (string.IsNullOrWhiteSpace(traderId))
        {
            throw new ArgumentException("Trader id is required.", nameof(traderId));
        }
    }
}
