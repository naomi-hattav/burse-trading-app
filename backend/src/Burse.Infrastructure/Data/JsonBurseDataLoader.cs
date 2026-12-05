using System.Text.Json;
using Burse.Application.Interfaces;
using Burse.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Burse.Infrastructure.Data;

public sealed class JsonBurseDataLoader : IBurseDataLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly BurseDataOptions _options;

    public JsonBurseDataLoader(IOptions<BurseDataOptions> options)
    {
        _options = options.Value;
    }

    public BurseSeedData Load()
    {
        var path = ResolvePath(_options.SeedFilePath);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Burse seed file was not found at '{path}'.", path);
        }

        var json = File.ReadAllText(path);
        var data = JsonSerializer.Deserialize<BurseDataFile>(json, JsonOptions)
            ?? throw new InvalidOperationException("Burse seed file could not be deserialized.");

        var shares = data.Shares
            .Select(s => new Share(s.Id, s.Name, s.CurrentPrice, s.Amount))
            .ToList();

        var traders = data.Traders
            .Select(t => new Trader(t.Id, t.Name, t.Money))
            .ToList();

        return new BurseSeedData(shares, traders);
    }

    private static string ResolvePath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return configuredPath;
        }

        // Try content/app base directory first, then current directory.
        var fromBase = Path.Combine(AppContext.BaseDirectory, configuredPath);
        if (File.Exists(fromBase))
        {
            return fromBase;
        }

        var fromCurrent = Path.Combine(Directory.GetCurrentDirectory(), configuredPath);
        if (File.Exists(fromCurrent))
        {
            return fromCurrent;
        }

        // Fall back to the base-directory candidate for a clear error message.
        return fromBase;
    }
}
