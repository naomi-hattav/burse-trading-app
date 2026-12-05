import { Order } from './order.model';
import { Trade } from './trade.model';

export interface Share {
  id: string;
  name: string;
  currentPrice: number;
  totalAmount: number;
}

export interface ShareDetails {
  share: Share;
  openOrders: Order[];
  recentTrades: Trade[];
}
