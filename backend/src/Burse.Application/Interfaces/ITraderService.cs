using Burse.Application.DTOs;

namespace Burse.Application.Interfaces;

public interface ITraderService
{
    IReadOnlyList<TraderSummaryDto> GetTraderSummaries();
    TraderDetailsDto? GetTraderDetails(string traderId);
    IReadOnlyList<TradeDto> GetRecentTrades(string traderId, int count = 8);
}
