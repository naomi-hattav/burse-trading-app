using Burse.Application.DTOs;
using Burse.Application.Interfaces;

namespace Burse.Application.Services;

public sealed class TradingService : ITradingService
{
    private readonly IExchangeStore _store;

    public TradingService(IExchangeStore store)
    {
        _store = store;
    }

    public OrderDto PlaceOrder(PlaceOrderRequest request)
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
        if (limitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Limit price cannot be negative.");
        }

        var order = _store.PlaceOrder(request.TraderId, request.ShareId, request.Side, request.Quantity, limitPrice);
        return MarketService.MapOrder(order);
    }
}
