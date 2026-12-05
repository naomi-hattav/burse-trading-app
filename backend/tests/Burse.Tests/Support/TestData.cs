using Burse.Application.Interfaces;
using Burse.Domain.Entities;
using Burse.Infrastructure.Data;
using Burse.Infrastructure.State;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Burse.Tests.Support;

internal static class TestData
{
    public static InMemoryExchangeStore CreateStoreFromJson()
    {
        var options = Options.Create(new BurseDataOptions
        {
            SeedFilePath = Path.Combine("Data", "BurseJson.json")
        });

        var loader = new JsonBurseDataLoader(options);
        return new InMemoryExchangeStore(loader, NullLogger<InMemoryExchangeStore>.Instance);
    }

    public static InMemoryExchangeStore CreateStore(BurseSeedData seed)
    {
        return new InMemoryExchangeStore(new FakeLoader(seed), NullLogger<InMemoryExchangeStore>.Instance);
    }

    public static BurseSeedData SmallSeed()
    {
        var shares = new List<Share>
        {
            new("1", "Apple", 100m, 10),
            new("2", "Microsoft", 200m, 5)
        };

        var traders = new List<Trader>
        {
            new("t1", "Alice", 1000m),
            new("t2", "Bob", 500m)
        };

        return new BurseSeedData(shares, traders);
    }

    private class FakeLoader(BurseSeedData seed) : IBurseDataLoader
    {
        public BurseSeedData Load() => seed;
    }
}
