namespace Burse.Application.DTOs;

public record TradeDto(
    string Id,
    string BuyOrderId,
    string SellOrderId,
    string ShareId,
    string BuyerTraderId,
    string SellerTraderId,
    int Quantity,
    decimal Price,
    decimal TotalValue,
    DateTimeOffset ExecutedAt);
