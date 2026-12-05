using Burse.Application.Interfaces;
using Burse.Domain.Entities;
using Burse.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Burse.Infrastructure.State;

public sealed class InMemoryExchangeStore : IExchangeStore
{
    public const string ExchangeTraderId = "exchange";

    private readonly object _sync = new();
    private readonly Dictionary<string, Share> _shares = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Trader> _traders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Order> _orders = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Trade> _trades = [];
    private readonly Dictionary<string, Holding> _holdings = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<InMemoryExchangeStore> _logger;
    private int _nextOrderNumber;
    private int _nextTradeNumber;

    public InMemoryExchangeStore(IBurseDataLoader dataLoader, ILogger<InMemoryExchangeStore> logger)
    {
        _logger = logger;
        var seed = dataLoader.Load();
        Initialize(seed);
    }

    private void Initialize(BurseSeedData seed)
    {
        lock (_sync)
        {
            foreach (var share in seed.Shares)
            {
                _shares[share.Id] = share;
            }

            foreach (var trader in seed.Traders)
            {
                _traders[trader.Id] = trader;
            }

            // Initialize exchange sell orders for all shares at their initial currentPrice and amount.
            foreach (var share in _shares.Values.OrderBy(s => s.Id, StringComparer.OrdinalIgnoreCase))
            {
                if (share.TotalAmount <= 0)
                {
                    continue;
                }

                var order = new Order(
                    id: NextOrderId(),
                    traderId: ExchangeTraderId,
                    shareId: share.Id,
                    side: OrderSide.Sell,
                    quantity: share.TotalAmount,
                    price: share.CurrentPrice,
                    createdAt: DateTimeOffset.UtcNow);

                _orders[order.Id] = order;
            }

            _logger.LogInformation(
                "Exchange store initialized with {ShareCount} shares, {TraderCount} traders, and {OrderCount} opening sell orders.",
                _shares.Count,
                _traders.Count,
                _orders.Count);
        }
    }

    public IReadOnlyList<Share> GetShares()
    {
        lock (_sync)
        {
            return _shares.Values
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .Select(CloneShare)
                .ToList();
        }
    }

    public Share? GetShare(string shareId)
    {
        lock (_sync)
        {
            return _shares.TryGetValue(shareId, out var share) ? CloneShare(share) : null;
        }
    }

    public IReadOnlyList<Trader> GetTraders()
    {
        lock (_sync)
        {
            return _traders.Values
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .Select(CloneTrader)
                .ToList();
        }
    }

    public Trader? GetTrader(string traderId)
    {
        lock (_sync)
        {
            return _traders.TryGetValue(traderId, out var trader) ? CloneTrader(trader) : null;
        }
    }

    public IReadOnlyList<Holding> GetHoldings(string traderId)
    {
        lock (_sync)
        {
            return _holdings.Values
                .Where(h => h.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase) && h.Quantity > 0)
                .OrderBy(h => h.ShareId, StringComparer.OrdinalIgnoreCase)
                .Select(h => new Holding(h.TraderId, h.ShareId, h.Quantity))
                .ToList();
        }
    }

    public IReadOnlyList<Order> GetOrders(string? shareId = null, string? traderId = null)
    {
        lock (_sync)
        {
            return _orders.Values
                .Where(o => shareId is null || o.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
                .Where(o => traderId is null || o.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(o => o.CreatedAt)
                .Select(CloneOrder)
                .ToList();
        }
    }

    public IReadOnlyList<Trade> GetTrades(string? shareId = null, string? traderId = null)
    {
        lock (_sync)
        {
            return _trades
                .Where(t => shareId is null || t.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
                .Where(t => traderId is null
                    || t.BuyerTraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase)
                    || t.SellerTraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.ExecutedAt)
                .Select(CloneTrade)
                .ToList();
        }
    }

    public Order PlaceOrder(string traderId, string shareId, OrderSide side, int quantity, decimal limitPrice)
    {
        lock (_sync)
        {
            if (!_shares.TryGetValue(shareId, out var share))
            {
                throw new KeyNotFoundException($"Share '{shareId}' was not found.");
            }

            if (!_traders.TryGetValue(traderId, out var trader))
            {
                throw new KeyNotFoundException($"Trader '{traderId}' was not found.");
            }

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
            }

            if (limitPrice < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limitPrice), "Limit price cannot be negative.");
            }

            if (side == OrderSide.Sell)
            {
                EnsureSellerHasHoldings(traderId, shareId, quantity);
            }
            else
            {
                EnsureBuyerHasFunds(trader, limitPrice * quantity);
            }

            var order = new Order(
                id: NextOrderId(),
                traderId: traderId,
                shareId: shareId,
                side: side,
                quantity: quantity,
                price: limitPrice,
                createdAt: DateTimeOffset.UtcNow);

            _orders[order.Id] = order;
            MatchOrder(order, share);

            _logger.LogInformation(
                "Order {OrderId} placed: {Side} {Quantity} {ShareName} @ {Price} by {TraderName}. Status: {Status}, Remaining: {Remaining}.",
                order.Id,
                order.Side,
                order.Quantity,
                share.Name,
                order.Price,
                trader.Name,
                order.Status,
                order.RemainingQuantity);

            return CloneOrder(order);
        }
    }

    public int UpdateSharePrices(Func<Share, decimal> priceCalculator)
    {
        lock (_sync)
        {
            var updated = 0;
            foreach (var share in _shares.Values)
            {
                var newPrice = priceCalculator(share);
                var rounded = Math.Max(0.01m, Math.Round(newPrice, 2, MidpointRounding.AwayFromZero));
                if (rounded == share.CurrentPrice)
                {
                    continue;
                }

                share.UpdatePrice(rounded);
                updated++;
            }

            if (updated > 0)
            {
                _logger.LogInformation("Updated prices for {UpdatedCount} shares.", updated);
            }

            return updated;
        }
    }

    private void MatchOrder(Order incoming, Share share)
    {
        if (incoming.Side == OrderSide.Buy)
        {
            MatchBuyOrder(incoming, share);
        }
        else
        {
            MatchSellOrder(incoming, share);
        }
    }

    private void MatchBuyOrder(Order buyOrder, Share share)
    {
        var sellers = _orders.Values
            .Where(o => o.Side == OrderSide.Sell)
            .Where(o => o.ShareId.Equals(buyOrder.ShareId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Status is OrderStatus.Pending or OrderStatus.PartiallyFilled)
            .Where(o => o.RemainingQuantity > 0)
            .Where(o => o.Price <= buyOrder.Price)
            .Where(o => !o.TraderId.Equals(buyOrder.TraderId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(o => o.Price)
            .ThenBy(o => o.CreatedAt)
            .ToList();

        foreach (var sellOrder in sellers)
        {
            if (buyOrder.RemainingQuantity <= 0)
            {
                break;
            }

            var tradeQuantity = Math.Min(buyOrder.RemainingQuantity, sellOrder.RemainingQuantity);
            var tradePrice = sellOrder.Price; // execute at resting order price
            var tradeValue = tradePrice * tradeQuantity;

            var buyer = _traders[buyOrder.TraderId];
            // Ensure buyer can afford this fill at execution price (should hold due to reservation check, but be safe).
            if (buyer.Money < tradeValue)
            {
                // Can't afford more fills at this point; stop matching.
                break;
            }

            ExecuteTrade(buyOrder, sellOrder, share, tradeQuantity, tradePrice);
        }
    }

    private void MatchSellOrder(Order sellOrder, Share share)
    {
        var buyers = _orders.Values
            .Where(o => o.Side == OrderSide.Buy)
            .Where(o => o.ShareId.Equals(sellOrder.ShareId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Status is OrderStatus.Pending or OrderStatus.PartiallyFilled)
            .Where(o => o.RemainingQuantity > 0)
            .Where(o => o.Price >= sellOrder.Price)
            .Where(o => !o.TraderId.Equals(sellOrder.TraderId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(o => o.Price)
            .ThenBy(o => o.CreatedAt)
            .ToList();

        foreach (var buyOrder in buyers)
        {
            if (sellOrder.RemainingQuantity <= 0)
            {
                break;
            }

            var tradeQuantity = Math.Min(sellOrder.RemainingQuantity, buyOrder.RemainingQuantity);
            var tradePrice = buyOrder.Price; // execute at resting order price
            var tradeValue = tradePrice * tradeQuantity;

            var buyer = _traders[buyOrder.TraderId];
            if (buyer.Money < tradeValue)
            {
                continue;
            }

            // Seller must still have holdings (should be true due to reservation at placement).
            if (!HasAvailableHoldings(sellOrder.TraderId, sellOrder.ShareId, tradeQuantity))
            {
                break;
            }

            ExecuteTrade(buyOrder, sellOrder, share, tradeQuantity, tradePrice);
        }
    }

    private void ExecuteTrade(Order buyOrder, Order sellOrder, Share share, int quantity, decimal price)
    {
        var tradeValue = price * quantity;
        var buyer = _traders[buyOrder.TraderId];

        buyer.Debit(tradeValue);

        // Credit seller only if it's a real trader (not the exchange).
        if (!IsExchange(sellOrder.TraderId) && _traders.TryGetValue(sellOrder.TraderId, out var seller))
        {
            seller.Credit(tradeValue);
            RemoveHolding(seller.Id, share.Id, quantity);
        }

        AddHolding(buyer.Id, share.Id, quantity);

        buyOrder.ApplyFill(quantity);
        sellOrder.ApplyFill(quantity);

        var trade = new Trade(
            id: NextTradeId(),
            buyOrderId: buyOrder.Id,
            sellOrderId: sellOrder.Id,
            shareId: share.Id,
            buyerTraderId: buyOrder.TraderId,
            sellerTraderId: sellOrder.TraderId,
            quantity: quantity,
            price: price,
            executedAt: DateTimeOffset.UtcNow);

        _trades.Add(trade);

        // Update share price to last trade price to reflect market activity.
        share.UpdatePrice(price);

        _logger.LogInformation(
            "Trade {TradeId} executed: {Quantity} {ShareName} @ {Price} (buyer: {BuyerId}, seller: {SellerId}).",
            trade.Id,
            quantity,
            share.Name,
            price,
            buyOrder.TraderId,
            sellOrder.TraderId);
    }

    private void EnsureBuyerHasFunds(Trader trader, decimal requiredAmount)
    {
        // Available funds = cash minus amount reserved by other open buy orders.
        var reserved = _orders.Values
            .Where(o => o.TraderId.Equals(trader.Id, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Side == OrderSide.Buy)
            .Where(o => o.Status is OrderStatus.Pending or OrderStatus.PartiallyFilled)
            .Sum(o => o.Price * o.RemainingQuantity);

        var available = trader.Money - reserved;
        if (available < requiredAmount)
        {
            throw new InvalidOperationException(
                $"Trader '{trader.Name}' does not have enough available funds. Required: {requiredAmount:0.##}, available: {available:0.##}.");
        }
    }

    private void EnsureSellerHasHoldings(string traderId, string shareId, int quantity)
    {
        if (!HasAvailableHoldings(traderId, shareId, quantity))
        {
            throw new InvalidOperationException(
                $"Trader '{traderId}' does not have enough available holdings of share '{shareId}' to sell {quantity}.");
        }
    }

    private bool HasAvailableHoldings(string traderId, string shareId, int quantity)
    {
        var holding = GetHoldingInternal(traderId, shareId);
        var owned = holding?.Quantity ?? 0;

        var reserved = _orders.Values
            .Where(o => o.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Side == OrderSide.Sell)
            .Where(o => o.Status is OrderStatus.Pending or OrderStatus.PartiallyFilled)
            .Sum(o => o.RemainingQuantity);

        return owned - reserved >= quantity;
    }

    private Holding? GetHoldingInternal(string traderId, string shareId)
    {
        _holdings.TryGetValue(HoldingKey(traderId, shareId), out var holding);
        return holding;
    }

    private void AddHolding(string traderId, string shareId, int quantity)
    {
        var key = HoldingKey(traderId, shareId);
        if (_holdings.TryGetValue(key, out var holding))
        {
            holding.Add(quantity);
        }
        else
        {
            _holdings[key] = new Holding(traderId, shareId, quantity);
        }
    }

    private void RemoveHolding(string traderId, string shareId, int quantity)
    {
        var key = HoldingKey(traderId, shareId);
        if (!_holdings.TryGetValue(key, out var holding))
        {
            throw new InvalidOperationException($"Trader '{traderId}' has no holding for share '{shareId}'.");
        }

        holding.Remove(quantity);
        if (holding.Quantity == 0)
        {
            _holdings.Remove(key);
        }
    }

    private string NextOrderId() => $"ord-{Interlocked.Increment(ref _nextOrderNumber)}";
    private string NextTradeId() => $"trd-{Interlocked.Increment(ref _nextTradeNumber)}";

    private static bool IsExchange(string traderId) =>
        traderId.Equals(ExchangeTraderId, StringComparison.OrdinalIgnoreCase);

    private static string HoldingKey(string traderId, string shareId) =>
        $"{traderId.ToUpperInvariant()}::{shareId.ToUpperInvariant()}";

    private static Share CloneShare(Share share) => new(share.Id, share.Name, share.CurrentPrice, share.TotalAmount);

    private static Trader CloneTrader(Trader trader) => new(trader.Id, trader.Name, trader.Money);

    private static Order CloneOrder(Order order)
    {
        var clone = new Order(order.Id, order.TraderId, order.ShareId, order.Side, order.Quantity, order.Price, order.CreatedAt);
        // Replay fills to reflect status/remaining quantity.
        var filled = order.Quantity - order.RemainingQuantity;
        if (filled > 0)
        {
            clone.ApplyFill(filled);
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            clone.Cancel();
        }

        return clone;
    }

    private static Trade CloneTrade(Trade trade) =>
        new(trade.Id, trade.BuyOrderId, trade.SellOrderId, trade.ShareId, trade.BuyerTraderId, trade.SellerTraderId, trade.Quantity, trade.Price, trade.ExecutedAt);
}
