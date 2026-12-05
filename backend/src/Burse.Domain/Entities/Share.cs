namespace Burse.Domain.Entities;

public class Share
{
    public Share(string id, string name, decimal currentPrice, int totalAmount)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Share id is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Share name is required.", nameof(name));
        }

        if (currentPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPrice), "Price cannot be negative.");
        }

        if (totalAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Amount cannot be negative.");
        }

        Id = id;
        Name = name;
        CurrentPrice = currentPrice;
        TotalAmount = totalAmount;
    }

    public string Id { get; }
    public string Name { get; }
    public decimal CurrentPrice { get; private set; }
    public int TotalAmount { get; }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(newPrice), "Price cannot be negative.");
        }

        CurrentPrice = newPrice;
    }
}
