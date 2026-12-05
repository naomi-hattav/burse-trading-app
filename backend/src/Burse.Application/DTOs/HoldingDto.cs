namespace Burse.Application.DTOs;

public record HoldingDto(
    string TraderId,
    string ShareId,
    string ShareName,
    int Quantity,
    decimal CurrentPrice,
    decimal MarketValue);
