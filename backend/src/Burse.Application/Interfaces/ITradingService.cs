using Burse.Application.DTOs;

namespace Burse.Application.Interfaces;

public interface ITradingService
{
    OrderDto PlaceOrder(PlaceOrderRequest request);
}
