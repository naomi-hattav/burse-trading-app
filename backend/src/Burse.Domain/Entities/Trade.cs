namespace Burse.Domain.Entities;

public class Trade
{
    public Trade(
        string id,
        string buyOrderId,
        string sellOrderId,
        string shareId,
        string buyerTraderId,
        string sellerTraderId,
        int quantity,
        decimal price,
        DateTimeOffset executedAt)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Trade id is required.", nameof(id));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        if (price < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price cannot be negative.");
        }

        Id = id;
        BuyOrderId = buyOrderId;
        SellOrderId = sellOrderId;
        ShareId = shareId;
        BuyerTraderId = buyerTraderId;
        SellerTraderId = sellerTraderId;
        Quantity = quantity;
        Price = price;
        ExecutedAt = executedAt;
    }

    public string Id { get; }
    public string BuyOrderId { get; }
    public string SellOrderId { get; }
    public string ShareId { get; }
    public string BuyerTraderId { get; }
    public string SellerTraderId { get; }
    public int Quantity { get; }
    public decimal Price { get; }
    public DateTimeOffset ExecutedAt { get; }

    public decimal TotalValue => Price * Quantity;
}
