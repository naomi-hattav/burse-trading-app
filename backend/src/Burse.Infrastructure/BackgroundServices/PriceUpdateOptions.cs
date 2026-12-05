namespace Burse.Infrastructure.BackgroundServices;

public sealed class PriceUpdateOptions
{
    public const string SectionName = "PriceUpdates";

    /// <summary>
    /// Whether periodic price updates are enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How often prices are updated.
    /// </summary>
    public int IntervalSeconds { get; set; } = 10;

    /// <summary>
    /// Maximum absolute percentage move applied per update tick (for example 0.03 = 3%).
    /// </summary>
    public decimal MaxChangePercent { get; set; } = 0.03m;
}
