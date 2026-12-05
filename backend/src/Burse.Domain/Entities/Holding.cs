namespace Burse.Domain.Entities;

public class Holding
{
    public Holding(string traderId, string shareId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(traderId))
        {
            throw new ArgumentException("Trader id is required.", nameof(traderId));
        }

        if (string.IsNullOrWhiteSpace(shareId))
        {
            throw new ArgumentException("Share id is required.", nameof(shareId));
        }

        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity cannot be negative.");
        }

        TraderId = traderId;
        ShareId = shareId;
        Quantity = quantity;
    }

    public string TraderId { get; }
    public string ShareId { get; }
    public int Quantity { get; private set; }

    public void Add(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        Quantity += quantity;
    }

    public void Remove(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        if (quantity > Quantity)
        {
            throw new InvalidOperationException("Cannot remove more shares than the holding contains.");
        }

        Quantity -= quantity;
    }
}
