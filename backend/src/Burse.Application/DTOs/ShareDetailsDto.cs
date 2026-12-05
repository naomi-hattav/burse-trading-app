namespace Burse.Application.DTOs;

public record ShareDetailsDto(
    ShareDto Share,
    IReadOnlyList<OrderDto> OpenOrders,
    IReadOnlyList<TradeDto> RecentTrades);
