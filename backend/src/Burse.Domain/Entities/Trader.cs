namespace Burse.Domain.Entities;

public class Trader
{
    public Trader(string id, string name, decimal money)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Trader id is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Trader name is required.", nameof(name));
        }

        if (money < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(money), "Money cannot be negative.");
        }

        Id = id;
        Name = name;
        Money = money;
    }

    public string Id { get; }
    public string Name { get; }
    public decimal Money { get; private set; }

    public void Debit(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Debit amount must be positive.");
        }

        if (Money < amount)
        {
            throw new InvalidOperationException("Trader does not have enough funds.");
        }

        Money -= amount;
    }

    public void Credit(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Credit amount must be positive.");
        }

        Money += amount;
    }
}
