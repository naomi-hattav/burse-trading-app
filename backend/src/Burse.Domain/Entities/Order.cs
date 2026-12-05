using Burse.Domain.Enums;

namespace Burse.Domain.Entities;

public class Order
{
    public Order(
        string id,
        string traderId,
        string shareId,
        OrderSide side,
        int quantity,
        decimal price,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Order id is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(traderId))
        {
            throw new ArgumentException("Trader id is required.", nameof(traderId));
        }

        if (string.IsNullOrWhiteSpace(shareId))
        {
            throw new ArgumentException("Share id is required.", nameof(shareId));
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
        TraderId = traderId;
        ShareId = shareId;
        Side = side;
        Quantity = quantity;
        RemainingQuantity = quantity;
        Price = price;
        Status = OrderStatus.Pending;
        CreatedAt = createdAt;
    }

    public string Id { get; }
    public string TraderId { get; }
    public string ShareId { get; }
    public OrderSide Side { get; }
    public int Quantity { get; }
    public int RemainingQuantity { get; private set; }
    public decimal Price { get; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public void ApplyFill(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Fill quantity must be positive.");
        }

        if (quantity > RemainingQuantity)
        {
            throw new InvalidOperationException("Cannot fill more than the remaining quantity.");
        }

        if (Status is OrderStatus.Filled or OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("Cannot fill an order that is already closed.");
        }

        RemainingQuantity -= quantity;
        Status = RemainingQuantity == 0 ? OrderStatus.Filled : OrderStatus.PartiallyFilled;
    }

    public bool IsOpen => Status is OrderStatus.Pending or OrderStatus.PartiallyFilled;

    public void Cancel()
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("Only open orders can be cancelled.");
        }

        Status = OrderStatus.Cancelled;
    }
}
