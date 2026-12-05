namespace Burse.Infrastructure.Data;

public sealed class BurseDataOptions
{
    public const string SectionName = "BurseData";

    /// <summary>
    /// Path to the Burse JSON seed file. Relative paths are resolved from the app base directory.
    /// </summary>
    public string SeedFilePath { get; set; } = Path.Combine("Data", "BurseJson.json");
}
