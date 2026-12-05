namespace Burse.Application.DTOs;

public record TraderDetailsDto(
    string Id,
    string Name,
    decimal Cash,
    IReadOnlyList<HoldingDto> Holdings,
    IReadOnlyList<OrderDto> OpenOrders);
