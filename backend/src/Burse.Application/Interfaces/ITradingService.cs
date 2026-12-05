using Burse.Application.DTOs;

namespace Burse.Application.Interfaces;

public interface ITradingService
{
    OrderDto PlaceBuyOrder(PlaceShareOrderRequest request);
    OrderDto PlaceSellOrder(PlaceShareOrderRequest request);
    OrderDto CancelBuyOrder(string orderId, string traderId);
    OrderDto CancelSellOrder(string orderId, string traderId);
}
