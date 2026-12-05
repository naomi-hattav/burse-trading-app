import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Order, PlaceShareOrderRequest, Share, ShareDetails, Trade, TraderDetails, TraderSummary } from '../models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly baseUrl = environment.apiBaseUrl;

  constructor(private readonly http: HttpClient) {}

  getShares(): Observable<Share[]> {
    return this.http.get<Share[]>(`${this.baseUrl}/market/shares`);
  }

  getShareDetails(shareId: string): Observable<ShareDetails> {
    return this.http.get<ShareDetails>(`${this.baseUrl}/market/shares/${encodeURIComponent(shareId)}`);
  }

  getTraders(): Observable<TraderSummary[]> {
    return this.http.get<TraderSummary[]>(`${this.baseUrl}/traders`);
  }

  getTraderDetails(traderId: string): Observable<TraderDetails> {
    return this.http.get<TraderDetails>(`${this.baseUrl}/traders/${encodeURIComponent(traderId)}`);
  }

  getTraderTrades(traderId: string): Observable<Trade[]> {
    return this.http.get<Trade[]>(`${this.baseUrl}/traders/${encodeURIComponent(traderId)}/trades`);
  }

  placeBuyOrder(request: PlaceShareOrderRequest): Observable<Order> {
    return this.http.post<Order>(`${this.baseUrl}/orders/buy`, request);
  }

  placeSellOrder(request: PlaceShareOrderRequest): Observable<Order> {
    return this.http.post<Order>(`${this.baseUrl}/orders/sell`, request);
  }

  cancelBuyOrder(orderId: string, traderId: string): Observable<Order> {
    const params = new HttpParams().set('traderId', traderId);
    return this.http.delete<Order>(`${this.baseUrl}/orders/buy/${encodeURIComponent(orderId)}`, { params });
  }

  cancelSellOrder(orderId: string, traderId: string): Observable<Order> {
    const params = new HttpParams().set('traderId', traderId);
    return this.http.delete<Order>(`${this.baseUrl}/orders/sell/${encodeURIComponent(orderId)}`, { params });
  }
}
