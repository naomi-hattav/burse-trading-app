using Burse.Domain.Entities;
using Burse.Domain.Enums;

namespace Burse.Application.Interfaces;

public interface IExchangeStore
{
    IReadOnlyList<Share> GetShares();
    Share? GetShare(string shareId);

    IReadOnlyList<Trader> GetTraders();
    Trader? GetTrader(string traderId);
    IReadOnlyList<Holding> GetHoldings(string traderId);

    IReadOnlyList<Order> GetOrders(string? shareId = null, string? traderId = null, bool openOnly = false);
    IReadOnlyList<Trade> GetTrades(string? shareId = null, string? traderId = null, int? limit = null);

    Order PlaceOrder(string traderId, string shareId, OrderSide side, int quantity, decimal limitPrice);
    Order CancelOrder(string orderId, string traderId, OrderSide side);

    /// <summary>
    /// Applies a price update to all shares. The calculator receives the current share and returns the new price.
    /// Returns the number of shares updated.
    /// </summary>
    int UpdateSharePrices(Func<Share, decimal> priceCalculator);
}
