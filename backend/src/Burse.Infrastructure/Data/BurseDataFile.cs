namespace Burse.Infrastructure.Data;

public class BurseDataFile
{
    public List<ShareRecord> Shares { get; set; } = [];
    public List<TraderRecord> Traders { get; set; } = [];
}

public class ShareRecord
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public int Amount { get; set; }
}

public class TraderRecord
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Money { get; set; }
}
