using Burse.Application.Interfaces;
using Burse.Domain.Entities;
using Burse.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Burse.Infrastructure.State;

public class InMemoryExchangeStore : IExchangeStore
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

    public IReadOnlyList<Order> GetOrders(string? shareId = null, string? traderId = null, bool openOnly = false)
    {
        lock (_sync)
        {
            return _orders.Values
                .Where(o => shareId is null || o.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
                .Where(o => traderId is null || o.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
                .Where(o => !openOnly || o.IsOpen)
                .OrderByDescending(o => o.CreatedAt)
                .Select(CloneOrder)
                .ToList();
        }
    }

    public IReadOnlyList<Trade> GetTrades(string? shareId = null, string? traderId = null, int? limit = null)
    {
        lock (_sync)
        {
            IEnumerable<Trade> query = _trades
                .Where(t => shareId is null || t.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
                .Where(t => traderId is null
                    || t.BuyerTraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase)
                    || t.SellerTraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.ExecutedAt);

            if (limit.HasValue)
            {
                query = query.Take(Math.Max(0, limit.Value));
            }

            return query.Select(CloneTrade).ToList();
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

            if (limitPrice <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limitPrice), "Limit price must be greater than zero.");
            }

            EnsureNoOppositeOpenOrder(trader, share, side);

            if (side == OrderSide.Sell)
            {
                EnsureSellerHasHoldings(trader, share, quantity);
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
            _logger.LogInformation(
                "Order placed: {OrderId} {Side} {Quantity} {ShareName} @ {Price} by {TraderName} ({TraderId}).",
                order.Id,
                order.Side,
                order.Quantity,
                share.Name,
                order.Price,
                trader.Name,
                trader.Id);

            MatchOrder(order, share);

            _logger.LogInformation(
                "Order status after matching: {OrderId} status={Status}, remaining={RemainingQuantity}.",
                order.Id,
                order.Status,
                order.RemainingQuantity);

            return CloneOrder(order);
        }
    }

    public Order CancelOrder(string orderId, string traderId, OrderSide side)
    {
        lock (_sync)
        {
            if (!_orders.TryGetValue(orderId, out var order))
            {
                throw new KeyNotFoundException($"Order '{orderId}' was not found.");
            }

            if (!order.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Cancellation rejected: trader {TraderId} attempted to cancel order {OrderId} owned by {OwnerTraderId}.",
                    traderId,
                    orderId,
                    order.TraderId);
                throw new InvalidOperationException("An order can only be cancelled by the trader who placed it.");
            }

            if (order.Side != side)
            {
                _logger.LogWarning(
                    "Cancellation rejected: order {OrderId} side is {ActualSide}, but {RequestedSide} cancel was requested.",
                    orderId,
                    order.Side,
                    side);
                throw new InvalidOperationException($"Order '{orderId}' is a {order.Side} order, not a {side} order.");
            }

            order.Cancel();

            _logger.LogInformation(
                "Order cancelled: {OrderId} {Side} {ShareId} by trader {TraderId}. RemainingQuantity={RemainingQuantity}.",
                order.Id,
                order.Side,
                order.ShareId,
                traderId,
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

                var oldPrice = share.CurrentPrice;
                share.UpdatePrice(rounded);
                updated++;

                _logger.LogInformation(
                    "Price tick updated: {ShareName} ({ShareId}) {OldPrice} -> {NewPrice}.",
                    share.Name,
                    share.Id,
                    oldPrice,
                    rounded);
            }

            return updated;
        }
    }

    private void EnsureNoOppositeOpenOrder(Trader trader, Share share, OrderSide side)
    {
        var oppositeSide = side == OrderSide.Buy ? OrderSide.Sell : OrderSide.Buy;
        var hasOppositeOpenOrder = _orders.Values.Any(o =>
            o.TraderId.Equals(trader.Id, StringComparison.OrdinalIgnoreCase) &&
            o.ShareId.Equals(share.Id, StringComparison.OrdinalIgnoreCase) &&
            o.Side == oppositeSide &&
            o.IsOpen);

        if (hasOppositeOpenOrder)
        {
            _logger.LogWarning(
                "Order rejected: trader {TraderId} already has an active {OppositeSide} order on share {ShareId}.",
                trader.Id,
                oppositeSide,
                share.Id);
            throw new InvalidOperationException(
                $"Trader '{trader.Name}' already has an active {oppositeSide.ToString().ToLowerInvariant()} order on '{share.Name}' and cannot place a {side.ToString().ToLowerInvariant()} order at the same time.");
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
            .Where(o => o.IsOpen)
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
            var tradePrice = sellOrder.Price;
            var tradeValue = tradePrice * tradeQuantity;

            var buyer = _traders[buyOrder.TraderId];
            if (buyer.Money < tradeValue)
            {
                _logger.LogWarning(
                    "Matching stopped for buy order {OrderId}: buyer {TraderId} has insufficient funds for next fill ({TradeValue} required).",
                    buyOrder.Id,
                    buyer.Id,
                    tradeValue);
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
            .Where(o => o.IsOpen)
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
            var tradePrice = buyOrder.Price;
            var tradeValue = tradePrice * tradeQuantity;

            var buyer = _traders[buyOrder.TraderId];
            if (buyer.Money < tradeValue)
            {
                _logger.LogWarning(
                    "Skipping buyer {BuyerId} for sell order {OrderId}: insufficient funds for fill ({TradeValue} required).",
                    buyer.Id,
                    sellOrder.Id,
                    tradeValue);
                continue;
            }

            if (!IsExchange(sellOrder.TraderId) && !HasAvailableHoldings(sellOrder.TraderId, sellOrder.ShareId, tradeQuantity, sellOrder.Id))
            {
                _logger.LogWarning(
                    "Matching stopped for sell order {OrderId}: seller {TraderId} has insufficient available holdings.",
                    sellOrder.Id,
                    sellOrder.TraderId);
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
        share.UpdatePrice(price);

        _logger.LogInformation(
            "Trade executed: {TradeId} {Quantity} {ShareName} @ {Price} (buyOrder={BuyOrderId}, sellOrder={SellOrderId}, buyer={BuyerId}, seller={SellerId}).",
            trade.Id,
            quantity,
            share.Name,
            price,
            buyOrder.Id,
            sellOrder.Id,
            buyOrder.TraderId,
            sellOrder.TraderId);
    }

    private void EnsureBuyerHasFunds(Trader trader, decimal requiredAmount)
    {
        var reserved = _orders.Values
            .Where(o => o.TraderId.Equals(trader.Id, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Side == OrderSide.Buy)
            .Where(o => o.IsOpen)
            .Sum(o => o.Price * o.RemainingQuantity);

        var available = trader.Money - reserved;
        if (available < requiredAmount)
        {
            _logger.LogWarning(
                "Order rejected: trader {TraderId} has insufficient funds. Required={Required}, Available={Available}.",
                trader.Id,
                requiredAmount,
                available);
            throw new InvalidOperationException(
                $"Trader '{trader.Name}' does not have enough available funds. Required: {requiredAmount:0.##}, available: {available:0.##}.");
        }
    }

    private void EnsureSellerHasHoldings(Trader trader, Share share, int quantity)
    {
        if (!HasAvailableHoldings(trader.Id, share.Id, quantity, excludingOrderId: null))
        {
            _logger.LogWarning(
                "Order rejected: trader {TraderId} has insufficient holdings for share {ShareId}. Requested={Quantity}.",
                trader.Id,
                share.Id,
                quantity);
            throw new InvalidOperationException(
                $"Trader '{trader.Name}' does not have enough available holdings of '{share.Name}' to sell {quantity}.");
        }
    }

    private bool HasAvailableHoldings(string traderId, string shareId, int quantity, string? excludingOrderId)
    {
        var owned = GetHoldingInternal(traderId, shareId)?.Quantity ?? 0;

        var reserved = _orders.Values
            .Where(o => o.TraderId.Equals(traderId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.ShareId.Equals(shareId, StringComparison.OrdinalIgnoreCase))
            .Where(o => o.Side == OrderSide.Sell)
            .Where(o => o.IsOpen)
            .Where(o => excludingOrderId is null || !o.Id.Equals(excludingOrderId, StringComparison.OrdinalIgnoreCase))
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
