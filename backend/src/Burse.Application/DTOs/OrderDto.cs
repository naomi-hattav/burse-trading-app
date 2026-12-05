namespace Burse.Application.DTOs;

public sealed record OrderDto(
    string Id,
    string TraderId,
    string ShareId,
    string Side,
    int Quantity,
    int RemainingQuantity,
    decimal Price,
    string Status,
    DateTimeOffset CreatedAt);
