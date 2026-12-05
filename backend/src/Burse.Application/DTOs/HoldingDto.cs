namespace Burse.Application.DTOs;

public sealed record HoldingDto(
    string TraderId,
    string ShareId,
    string ShareName,
    int Quantity,
    decimal CurrentPrice,
    decimal MarketValue);
