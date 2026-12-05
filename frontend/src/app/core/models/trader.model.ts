import { Holding } from './holding.model';
import { Order } from './order.model';

export interface TraderSummary {
  id: string;
  name: string;
}

export interface TraderDetails {
  id: string;
  name: string;
  cash: number;
  holdings: Holding[];
  openOrders: Order[];
}
