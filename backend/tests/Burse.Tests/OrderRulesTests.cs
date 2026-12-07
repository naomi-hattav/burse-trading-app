using Burse.Domain.Enums;
using Burse.Tests.Support;

namespace Burse.Tests;

public class OrderRulesTests
{
    [Fact]
    public void PlaceBuyOrder_ValidRequest_PlacesOpenOrder()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        // Price below exchange ask (100) so it won't match.
        var order = store.PlaceOrder("t1", "1", OrderSide.Buy, 2, 90m);

        Assert.Equal("t1", order.TraderId);
        Assert.Equal("1", order.ShareId);
        Assert.Equal(OrderSide.Buy, order.Side);
        Assert.Equal(2, order.Quantity);
        Assert.Equal(2, order.RemainingQuantity);
        Assert.Equal(90m, order.Price);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void PlaceSellOrder_WithSufficientHoldings_PlacesOrder()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        // Give trader t1 holdings by buying from the exchange.
        var buy = store.PlaceOrder("t1", "1", OrderSide.Buy, 3, 100m);
        Assert.Equal(OrderStatus.Filled, buy.Status);

        var sell = store.PlaceOrder("t1", "1", OrderSide.Sell, 2, 120m);

        Assert.Equal(OrderSide.Sell, sell.Side);
        Assert.Equal(OrderStatus.Pending, sell.Status);
        Assert.Equal(2, sell.RemainingQuantity);
    }

    [Fact]
    public void CancelBuyOrder_OpenOrder_CancelsOrder()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());
        var order = store.PlaceOrder("t1", "1", OrderSide.Buy, 1, 50m);

        var cancelled = store.CancelOrder(order.Id, "t1", OrderSide.Buy);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(1, cancelled.RemainingQuantity);
    }

    [Fact]
    public void CancelSellOrder_OpenOrder_CancelsOrder()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());
        store.PlaceOrder("t1", "1", OrderSide.Buy, 2, 100m); // acquire holdings
        var sell = store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 150m);

        var cancelled = store.CancelOrder(sell.Id, "t1", OrderSide.Sell);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public void PlaceBuyOrder_InsufficientCash_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        // t2 has 500 cash, trying to buy 10 @ 100 = 1000.
        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.PlaceOrder("t2", "1", OrderSide.Buy, 10, 100m));

        Assert.Contains("enough available funds", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PlaceSellOrder_InsufficientHoldings_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 100m));

        Assert.Contains("enough available holdings", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PlaceOrder_NonExistentTrader_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        Assert.Throws<KeyNotFoundException>(() =>
            store.PlaceOrder("missing", "1", OrderSide.Buy, 1, 100m));
    }

    [Fact]
    public void PlaceOrder_NonExistentShare_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        Assert.Throws<KeyNotFoundException>(() =>
            store.PlaceOrder("t1", "missing", OrderSide.Buy, 1, 100m));
    }

    [Fact]
    public void CancelOrder_NonExistentOrder_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        Assert.Throws<KeyNotFoundException>(() =>
            store.CancelOrder("missing", "t1", OrderSide.Buy));
    }

    [Fact]
    public void CancelOrder_WrongTrader_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());
        var order = store.PlaceOrder("t1", "1", OrderSide.Buy, 1, 50m);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.CancelOrder(order.Id, "t2", OrderSide.Buy));

        Assert.Contains("only be cancelled by the trader who placed it", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CancelOrder_AlreadyFilledOrder_Throws()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());
        // Matches exchange sell immediately and becomes Filled.
        var order = store.PlaceOrder("t1", "1", OrderSide.Buy, 1, 100m);
        Assert.Equal(OrderStatus.Filled, order.Status);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.CancelOrder(order.Id, "t1", OrderSide.Buy));

        Assert.Contains("Only open orders can be cancelled", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TraderCannotHaveActiveBuyAndSellOnSameShare()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        // Place an open buy order (no match).
        store.PlaceOrder("t1", "1", OrderSide.Buy, 1, 50m);

        // Give t1 holdings so the sell validation would otherwise pass.
        store.PlaceOrder("t1", "2", OrderSide.Buy, 1, 200m);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 150m));

        Assert.Contains("active buy order", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TraderCannotHaveActiveSellAndBuyOnSameShare()
    {
        var store = TestData.CreateStore(TestData.SmallSeed());

        // Acquire holdings then place an open sell order.
        store.PlaceOrder("t1", "1", OrderSide.Buy, 2, 100m);
        store.PlaceOrder("t1", "1", OrderSide.Sell, 1, 150m);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            store.PlaceOrder("t1", "1", OrderSide.Buy, 1, 90m));

        Assert.Contains("active sell order", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
