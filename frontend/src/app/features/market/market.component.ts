import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subscription, interval } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { TraderSessionService } from '../../core/services/trader-session.service';
import { Order, Share, ShareDetails, TraderDetails } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';
import { LineChartComponent, LineChartPoint } from '../../shared/components/line-chart/line-chart.component';

type NoticeType = 'success' | 'error';

interface Notice {
  type: NoticeType;
  text: string;
}

@Component({
  selector: 'app-market',
  standalone: true,
  imports: [CommonModule, FormsModule, LineChartComponent],
  templateUrl: './market.component.html',
  styleUrls: ['./market.component.css']
})
export class MarketComponent implements OnInit, OnDestroy {
  shares: Share[] = [];
  selectedShareId: string | null = null;
  selectedShare: ShareDetails | null = null;
  traderDetails: TraderDetails | null = null;

  loadingShares = false;
  loadingDetails = false;
  placingBuy = false;
  placingSell = false;
  cancellingOrderId: string | null = null;

  sharesError: string | null = null;
  detailsError: string | null = null;
  notice: Notice | null = null;

  buyQuantity: number | null = null;
  buyPrice: number | null = null;
  sellQuantity: number | null = null;
  sellPrice: number | null = null;

  private refreshSub?: Subscription;
  private readonly refreshMs = 5000;

  constructor(
    private readonly api: ApiService,
    private readonly session: TraderSessionService
  ) {}

  ngOnInit(): void {
    this.loadShares(true);
    this.loadTraderDetails();
    this.refreshSub = interval(this.refreshMs).subscribe(() => {
      this.loadShares(false);
      if (this.selectedShareId) {
        this.loadShareDetails(this.selectedShareId, false);
      }
      this.loadTraderDetails(false);
    });
  }

  ngOnDestroy(): void {
    this.refreshSub?.unsubscribe();
  }

  get traderId(): string | null {
    return this.session.traderId;
  }

  loadShares(showLoading = true): void {
    if (showLoading) {
      this.loadingShares = true;
    }
    this.sharesError = null;
    this.api.getShares().subscribe({
      next: (shares) => {
        this.shares = shares;
        this.loadingShares = false;
      },
      error: (err: ApiError) => {
        this.sharesError = err?.message ?? 'Failed to load shares.';
        this.loadingShares = false;
      }
    });
  }

  loadTraderDetails(showError = true): void {
    const traderId = this.traderId;
    if (!traderId) {
      return;
    }
    this.api.getTraderDetails(traderId).subscribe({
      next: (details) => {
        this.traderDetails = details;
      },
      error: (err: ApiError) => {
        if (showError) {
          this.notice = { type: 'error', text: err?.message ?? 'Failed to load your trader details.' };
        }
      }
    });
  }

  selectShare(share: Share): void {
    if (this.selectedShareId === share.id) {
      this.selectedShareId = null;
      this.selectedShare = null;
      this.detailsError = null;
      return;
    }
    this.selectedShareId = share.id;
    this.buyPrice = share.currentPrice;
    this.sellPrice = share.currentPrice;
    this.buyQuantity = null;
    this.sellQuantity = null;
    this.notice = null;
    this.loadShareDetails(share.id, true);
  }

  loadShareDetails(shareId: string, showLoading: boolean): void {
    if (showLoading) {
      this.loadingDetails = true;
    }
    this.detailsError = null;
    this.api.getShareDetails(shareId).subscribe({
      next: (details) => {
        if (this.selectedShareId === shareId) {
          this.selectedShare = details;
          // Keep form prices in sync only when user hasn't typed a custom value yet.
          if (this.buyPrice == null) this.buyPrice = details.share.currentPrice;
          if (this.sellPrice == null) this.sellPrice = details.share.currentPrice;
        }
        this.loadingDetails = false;
      },
      error: (err: ApiError) => {
        this.detailsError = err?.message ?? 'Failed to load share details.';
        this.loadingDetails = false;
      }
    });
  }

  manualRefresh(): void {
    this.loadShares(true);
    this.loadTraderDetails(false);
    if (this.selectedShareId) {
      this.loadShareDetails(this.selectedShareId, true);
    }
  }

  isSelected(share: Share): boolean {
    return this.selectedShareId === share.id;
  }

  get holdingForSelected(): number {
    const shareId = this.selectedShareId;
    if (!shareId || !this.traderDetails) return 0;
    return this.traderDetails.holdings.find(h => h.shareId === shareId)?.quantity ?? 0;
  }

  get reservedSellForSelected(): number {
    const shareId = this.selectedShareId;
    if (!shareId || !this.traderDetails) return 0;
    return this.traderDetails.openOrders
      .filter(o => o.shareId === shareId && o.side === 'Sell')
      .reduce((sum, o) => sum + o.remainingQuantity, 0);
  }

  get reservedBuyCashForSelected(): number {
    // Reserved across all shares matters for cash; show total reserved cash.
    if (!this.traderDetails) return 0;
    return this.traderDetails.openOrders
      .filter(o => o.side === 'Buy')
      .reduce((sum, o) => sum + (o.remainingQuantity * o.price), 0);
  }

  get availableCash(): number {
    if (!this.traderDetails) return 0;
    return this.traderDetails.cash - this.reservedBuyCashForSelected;
  }

  get availableHoldingForSelected(): number {
    return Math.max(0, this.holdingForSelected - this.reservedSellForSelected);
  }

  get hasActiveBuyOnSelected(): boolean {
    return this.hasActiveOrderOnSelected('Buy');
  }

  get hasActiveSellOnSelected(): boolean {
    return this.hasActiveOrderOnSelected('Sell');
  }

  hasActiveOrderOnSelected(side: 'Buy' | 'Sell'): boolean {
    const shareId = this.selectedShareId;
    if (!shareId || !this.traderDetails) return false;
    return this.traderDetails.openOrders.some(o => o.shareId === shareId && o.side === side);
  }

  get buyValidationMessage(): string | null {
    if (!this.traderDetails || !this.selectedShareId) return null;
    if (this.hasActiveSellOnSelected) {
      return 'You already have an active SELL order on this share. Cancel it before placing a BUY order.';
    }
    const qty = this.buyQuantity ?? 0;
    const price = this.buyPrice ?? 0;
    if (qty <= 0 || price <= 0) {
      return (this.buyQuantity != null || this.buyPrice !== this.selectedShare?.share.currentPrice)
        ? 'Enter a quantity and price greater than 0.'
        : 'Enter quantity and price to place a buy order.';
    }
    const cost = qty * price;
    if (cost > this.availableCash) {
      return `Insufficient available cash. Needed ${this.formatNum(cost)}, available ${this.formatNum(this.availableCash)}.`;
    }
    return null;
  }

  get sellValidationMessage(): string | null {
    if (!this.traderDetails || !this.selectedShareId) return null;
    if (this.hasActiveBuyOnSelected) {
      return 'You already have an active BUY order on this share. Cancel it before placing a SELL order.';
    }
    const qty = this.sellQuantity ?? 0;
    const price = this.sellPrice ?? 0;
    if (qty <= 0 || price <= 0) {
      return (this.sellQuantity != null || this.sellPrice !== this.selectedShare?.share.currentPrice)
        ? 'Enter a quantity and price greater than 0.'
        : 'Enter quantity and price to place a sell order.';
    }
    if (qty > this.availableHoldingForSelected) {
      return `Insufficient available holdings. You can sell up to ${this.availableHoldingForSelected}.`;
    }
    return null;
  }

  canSubmitBuy(): boolean {
    return !this.placingBuy && !!this.traderDetails && !this.buyValidationMessage && !!this.traderId && !!this.selectedShareId
      && (this.buyQuantity ?? 0) > 0 && (this.buyPrice ?? 0) > 0;
  }

  canSubmitSell(): boolean {
    return !this.placingSell && !!this.traderDetails && !this.sellValidationMessage && !!this.traderId && !!this.selectedShareId
      && (this.sellQuantity ?? 0) > 0 && (this.sellPrice ?? 0) > 0;
  }

  placeBuy(): void {
    const traderId = this.traderId;
    const shareId = this.selectedShareId;
    if (!traderId || !shareId || this.buyValidationMessage) return;
    const quantity = Math.floor(this.buyQuantity ?? 0);
    const limitPrice = Number(this.buyPrice ?? 0);

    this.placingBuy = true;
    this.notice = null;
    this.api.placeBuyOrder({ traderId, shareId, quantity, limitPrice }).subscribe({
      next: (order) => {
        this.placingBuy = false;
        this.notice = { type: 'success', text: `Buy order #${order.id} placed for ${order.quantity} @ ${this.formatNum(order.price)}.` };
        this.buyQuantity = null;
        this.afterOrderChange(shareId);
      },
      error: (err: ApiError) => {
        this.placingBuy = false;
        this.notice = { type: 'error', text: err?.message ?? 'Failed to place buy order.' };
      }
    });
  }

  placeSell(): void {
    const traderId = this.traderId;
    const shareId = this.selectedShareId;
    if (!traderId || !shareId || this.sellValidationMessage) return;
    const quantity = Math.floor(this.sellQuantity ?? 0);
    const limitPrice = Number(this.sellPrice ?? 0);

    this.placingSell = true;
    this.notice = null;
    this.api.placeSellOrder({ traderId, shareId, quantity, limitPrice }).subscribe({
      next: (order) => {
        this.placingSell = false;
        this.notice = { type: 'success', text: `Sell order #${order.id} placed for ${order.quantity} @ ${this.formatNum(order.price)}.` };
        this.sellQuantity = null;
        this.afterOrderChange(shareId);
      },
      error: (err: ApiError) => {
        this.placingSell = false;
        this.notice = { type: 'error', text: err?.message ?? 'Failed to place sell order.' };
      }
    });
  }

  canCancel(order: Order): boolean {
    return order.traderId === this.traderId && (order.status === 'Pending' || order.status === 'PartiallyFilled');
  }

  cancelOrder(order: Order): void {
    const traderId = this.traderId;
    if (!traderId || !this.canCancel(order)) return;
    this.cancellingOrderId = order.id;
    this.notice = null;

    const request$ = order.side === 'Buy'
      ? this.api.cancelBuyOrder(order.id, traderId)
      : this.api.cancelSellOrder(order.id, traderId);

    request$.subscribe({
      next: (cancelled) => {
        this.cancellingOrderId = null;
        this.notice = { type: 'success', text: `${cancelled.side} order #${cancelled.id} cancelled.` };
        this.afterOrderChange(order.shareId);
      },
      error: (err: ApiError) => {
        this.cancellingOrderId = null;
        this.notice = { type: 'error', text: err?.message ?? 'Failed to cancel order.' };
      }
    });
  }

  private afterOrderChange(shareId: string): void {
    this.loadShares(false);
    this.loadTraderDetails(false);
    if (this.selectedShareId === shareId) {
      this.loadShareDetails(shareId, false);
    }
  }

  get sharePriceChartPoints(): LineChartPoint[] {
    const details = this.selectedShare;
    if (!details) return [];
    const trades = [...details.recentTrades].sort(
      (a, b) => new Date(a.executedAt).getTime() - new Date(b.executedAt).getTime()
    );
    return trades.map((t, index) => ({
      label: this.shortTime(t.executedAt, index + 1),
      value: t.price
    }));
  }

  private shortTime(value: string, seq: number): string {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return `#${seq}`;
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  formatNum(value: number): string {
    return Number(value).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  trackByShareId(_: number, share: Share): string {
    return share.id;
  }

  trackByOrderId(_: number, order: Order): string {
    return order.id;
  }

  trackByTradeId(_: number, trade: { id: string }): string {
    return trade.id;
  }
}
