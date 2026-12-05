using Burse.Application.Interfaces;
using Burse.Application.Services;
using Burse.Domain.Entities;
using Burse.Domain.Enums;
using Burse.Infrastructure.State;
using Burse.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Burse.Tests;

public class QueryServiceTests
{
    [Fact]
    public void GetShareDetails_ReturnsShareOpenOrdersAndLast10Trades()
    {
        var store = CreateStore(shareAmount: 12, traderCash: 100_000m);
        var marketService = new MarketService(store);

        // Acquire all exchange liquidity so subsequent trades are between traders.
        store.PlaceOrder("t1", "1", OrderSide.Buy, 12, 100m);

        // Create 12 trader-to-trader trades.
        for (var i = 0; i < 12; i++)
        {
            store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 100m + i);
            store.PlaceOrder("t2", "1", OrderSide.Buy, 1, 100m + i);
        }

        // Add an open order (no matching counterparty at this price).
        store.PlaceOrder("t2", "1", OrderSide.Buy, 1, 50m);

        var details = marketService.GetShareDetails("1");

        Assert.NotNull(details);
        Assert.Equal("1", details!.Share.Id);
        Assert.Equal("Apple", details.Share.Name);

        Assert.Contains(details.OpenOrders, o => o.TraderId == "t2" && o.Side == "Buy" && o.Status == "Pending");
        Assert.All(details.OpenOrders, o => Assert.True(o.Status is "Pending" or "PartiallyFilled"));

        Assert.Equal(10, details.RecentTrades.Count);
        var timestamps = details.RecentTrades.Select(t => t.ExecutedAt).ToList();
        Assert.Equal(timestamps.OrderByDescending(t => t).ToList(), timestamps);
    }

    [Fact]
    public void GetTraderDetails_ReturnsOpenOrdersHoldingsAndCash()
    {
        var store = CreateStore(shareAmount: 20, traderCash: 1000m);
        var traderService = new TraderService(store);

        // Buy 5 from exchange (filled) and place an open buy order.
        store.PlaceOrder("t1", "1", OrderSide.Buy, 5, 100m);
        store.PlaceOrder("t1", "1", OrderSide.Buy, 2, 50m); // open (below ask)

        var details = traderService.GetTraderDetails("t1");

        Assert.NotNull(details);
        Assert.Equal("t1", details!.Id);
        Assert.Equal("Alice", details.Name);
        Assert.Equal(500m, details.Cash); // 1000 - (5*100)

        var holding = Assert.Single(details.Holdings);
        Assert.Equal("1", holding.ShareId);
        Assert.Equal(5, holding.Quantity);

        var openOrder = Assert.Single(details.OpenOrders);
        Assert.Equal(OrderSide.Buy.ToString(), openOrder.Side);
        Assert.Equal(2, openOrder.RemainingQuantity);
        Assert.Equal(50m, openOrder.Price);
    }

    [Fact]
    public void GetRecentTradesForTrader_ReturnsLast8Trades()
    {
        var store = CreateStore(shareAmount: 10, traderCash: 100_000m);
        var traderService = new TraderService(store);

        // Acquire all exchange liquidity, then execute 10 trader-to-trader trades.
        store.PlaceOrder("t1", "1", OrderSide.Buy, 10, 100m);
        for (var i = 0; i < 10; i++)
        {
            store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 100m);
            store.PlaceOrder("t2", "1", OrderSide.Buy, 1, 100m);
        }

        var trades = traderService.GetRecentTrades("t1", 8);

        Assert.Equal(8, trades.Count);
        Assert.All(trades, t => Assert.True(t.BuyerTraderId == "t1" || t.SellerTraderId == "t1"));

        var timestamps = trades.Select(t => t.ExecutedAt).ToList();
        Assert.Equal(timestamps.OrderByDescending(t => t).ToList(), timestamps);
    }

    private static InMemoryExchangeStore CreateStore(int shareAmount, decimal traderCash)
    {
        var seed = new BurseSeedData(
            new List<Share> { new("1", "Apple", 100m, shareAmount) },
            new List<Trader>
            {
                new("t1", "Alice", traderCash),
                new("t2", "Bob", traderCash)
            });

        return new InMemoryExchangeStore(new FakeLoader(seed), NullLogger<InMemoryExchangeStore>.Instance);
    }

    private class FakeLoader(BurseSeedData seed) : Burse.Application.Interfaces.IBurseDataLoader
    {
        public BurseSeedData Load() => seed;
    }
}
