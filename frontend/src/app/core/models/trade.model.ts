export interface Trade {
  id: string;
  buyOrderId: string;
  sellOrderId: string;
  shareId: string;
  buyerTraderId: string;
  sellerTraderId: string;
  quantity: number;
  price: number;
  totalValue: number;
  executedAt: string;
}
