namespace Burse.Application.DTOs;

public record PlaceShareOrderRequest(
    string TraderId,
    string ShareId,
    int Quantity,
    decimal? LimitPrice);
