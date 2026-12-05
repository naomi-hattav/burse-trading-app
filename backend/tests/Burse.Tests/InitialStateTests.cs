using Burse.Domain.Enums;
using Burse.Tests.Support;

namespace Burse.Tests;

public class InitialStateTests
{
    [Fact]
    public void LoadFromJson_SeedsSharesTradersAndExchangeSellOrders()
    {
        var store = TestData.CreateStoreFromJson();

        var shares = store.GetShares();
        var traders = store.GetTraders();
        var orders = store.GetOrders();

        Assert.Equal(16, shares.Count);
        Assert.Equal(20, traders.Count);
        Assert.Equal(16, orders.Count);

        var apple = shares.Single(s => s.Id == "1");
        Assert.Equal("Apple", apple.Name);
        Assert.Equal(230m, apple.CurrentPrice);
        Assert.Equal(15000, apple.TotalAmount);

        var amit = traders.Single(t => t.Id == "1");
        Assert.Equal("Amit", amit.Name);
        Assert.Equal(10_000_000m, amit.Money);

        // Every share should have one opening exchange sell order at initial price and amount.
        foreach (var share in shares)
        {
            var sellOrder = orders.Single(o => o.ShareId == share.Id && o.Side == OrderSide.Sell);
            Assert.Equal("exchange", sellOrder.TraderId);
            Assert.Equal(share.CurrentPrice, sellOrder.Price);
            Assert.Equal(share.TotalAmount, sellOrder.Quantity);
            Assert.Equal(share.TotalAmount, sellOrder.RemainingQuantity);
            Assert.Equal(OrderStatus.Pending, sellOrder.Status);
        }
    }
}
