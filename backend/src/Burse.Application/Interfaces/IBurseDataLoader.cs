using Burse.Domain.Entities;

namespace Burse.Application.Interfaces;

public interface IBurseDataLoader
{
    BurseSeedData Load();
}

public sealed record BurseSeedData(
    IReadOnlyList<Share> Shares,
    IReadOnlyList<Trader> Traders);
