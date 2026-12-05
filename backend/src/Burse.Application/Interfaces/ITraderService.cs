using Burse.Application.DTOs;

namespace Burse.Application.Interfaces;

public interface ITraderService
{
    IReadOnlyList<TraderDto> GetTraders();
    TraderDto? GetTrader(string traderId);
    IReadOnlyList<HoldingDto> GetHoldings(string traderId);
    IReadOnlyList<OrderDto> GetOrders(string traderId);
}
