using Burse.Application.Interfaces;
using Burse.Domain.Entities;
using Burse.Domain.Enums;
using Burse.Infrastructure.State;
using Burse.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Burse.Tests;

public class MatchingTests
{
    [Fact]
    public void MatchBuyAndSell_FromDifferentTraders_UpdatesPriceCashHoldingsAndRecordsTrade()
    {
        var store = CreateStore();

        // t1 buys from exchange to obtain holdings (5 @ 100 = 500).
        var seedBuy = store.PlaceOrder("t1", "1", OrderSide.Buy, 5, 100m);
        Assert.Equal(OrderStatus.Filled, seedBuy.Status);

        // t1 places a sell order.
        var sell = store.PlaceOrder("t1", "1", OrderSide.Sell, 5, 110m);
        Assert.Equal(OrderStatus.Pending, sell.Status);

        // t2 places a matching buy order (price >= sell price). Executes at resting sell price (110).
        var buy = store.PlaceOrder("t2", "1", OrderSide.Buy, 5, 120m);

        Assert.Equal(OrderStatus.Filled, buy.Status);

        var updatedSell = store.GetOrders(traderId: "t1").Single(o => o.Id == sell.Id);
        Assert.Equal(OrderStatus.Filled, updatedSell.Status);
        Assert.Equal(0, updatedSell.RemainingQuantity);

        // Share price updated to execution price.
        var share = store.GetShare("1");
        Assert.NotNull(share);
        Assert.Equal(110m, share!.CurrentPrice);

        // Cash updated.
        var t1 = store.GetTrader("t1");
        var t2 = store.GetTrader("t2");
        Assert.NotNull(t1);
        Assert.NotNull(t2);
        Assert.Equal(1050m, t1!.Money); // 1000 - 500 + 550
        Assert.Equal(450m, t2!.Money);  // 1000 - 550

        // Holdings updated.
        var t1Holdings = store.GetHoldings("t1");
        var t2Holdings = store.GetHoldings("t2");
        Assert.Empty(t1Holdings); // sold all 5
        var t2Holding = Assert.Single(t2Holdings);
        Assert.Equal("1", t2Holding.ShareId);
        Assert.Equal(5, t2Holding.Quantity);

        // Trade recorded.
        var trades = store.GetTrades(shareId: "1");
        var trade = Assert.Single(trades, t => t.BuyerTraderId == "t2" && t.SellerTraderId == "t1");
        Assert.Equal(buy.Id, trade.BuyOrderId);
        Assert.Equal(sell.Id, trade.SellOrderId);
        Assert.Equal(5, trade.Quantity);
        Assert.Equal(110m, trade.Price);
        Assert.True(trade.ExecutedAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public void MatchOrders_SupportsPartialFills()
    {
        var store = CreateStore();

        // t1 gets 5 shares from exchange.
        store.PlaceOrder("t1", "1", OrderSide.Buy, 5, 100m);

        // t1 sells 5 @ 100.
        var sell = store.PlaceOrder("t1", "1", OrderSide.Sell, 5, 100m);
        Assert.Equal(OrderStatus.Pending, sell.Status);

        // t2 buys only 2 @ 100 -> partial fill.
        var buy = store.PlaceOrder("t2", "1", OrderSide.Buy, 2, 100m);

        Assert.Equal(OrderStatus.Filled, buy.Status);
        Assert.Equal(0, buy.RemainingQuantity);

        var updatedSell = store.GetOrders(traderId: "t1").Single(o => o.Id == sell.Id);
        Assert.Equal(OrderStatus.PartiallyFilled, updatedSell.Status);
        Assert.Equal(3, updatedSell.RemainingQuantity);

        // Another buyer fills the rest.
        var buy2 = store.PlaceOrder("t2", "1", OrderSide.Buy, 3, 100m);
        Assert.Equal(OrderStatus.Filled, buy2.Status);

        var finalSell = store.GetOrders(traderId: "t1").Single(o => o.Id == sell.Id);
        Assert.Equal(OrderStatus.Filled, finalSell.Status);
        Assert.Equal(0, finalSell.RemainingQuantity);

        var trades = store.GetTrades(shareId: "1")
            .Where(t => t.SellerTraderId == "t1")
            .ToList();
        Assert.Equal(2, trades.Count);
        Assert.Equal(5, trades.Sum(t => t.Quantity));
    }

    private static InMemoryExchangeStore CreateStore()
    {
        var seed = new BurseSeedData(
            new List<Share>
            {
                new("1", "Apple", 100m, 5)
            },
            new List<Trader>
            {
                new("t1", "Alice", 1000m),
                new("t2", "Bob", 1000m)
            });

        return new InMemoryExchangeStore(new FakeLoader(seed), NullLogger<InMemoryExchangeStore>.Instance);
    }

    private class FakeLoader(BurseSeedData seed) : IBurseDataLoader
    {
        public BurseSeedData Load() => seed;
    }
}
