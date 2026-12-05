namespace Burse.Application.DTOs;

public record OrderDto(
    string Id,
    string TraderId,
    string ShareId,
    string Side,
    int Quantity,
    int RemainingQuantity,
    decimal Price,
    string Status,
    DateTimeOffset CreatedAt);
