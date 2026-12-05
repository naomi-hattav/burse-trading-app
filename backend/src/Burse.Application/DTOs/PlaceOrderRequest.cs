using Burse.Domain.Enums;

namespace Burse.Application.DTOs;

public sealed record PlaceOrderRequest(
    string TraderId,
    string ShareId,
    OrderSide Side,
    int Quantity,
    decimal? LimitPrice);
