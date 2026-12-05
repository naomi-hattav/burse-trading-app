export type OrderSide = 'Buy' | 'Sell';
export type OrderStatus = 'Pending' | 'PartiallyFilled' | 'Filled' | 'Cancelled';

export interface Order {
  id: string;
  traderId: string;
  shareId: string;
  side: OrderSide;
  quantity: number;
  remainingQuantity: number;
  price: number;
  status: OrderStatus;
  createdAt: string;
}

export interface PlaceShareOrderRequest {
  traderId: string;
  shareId: string;
  quantity: number;
  limitPrice?: number | null;
}
