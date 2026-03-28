import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface LookupItem {
  id: number;
  name: string;
}

export interface LookupLocation {
  id: number;
  code: string;
  name: string;
}

export interface PurchaseBillItemPayload {
  itemId: number;
  locationId: number;
  cost: number;
  price: number;
  quantity: number;
  discountPercentage: number;
}

export interface PurchaseBillCreatePayload {
  clientRequestId?: string;
  createdAt?: string;
  items: PurchaseBillItemPayload[];
}

export interface PurchaseBillCreateResponse {
  message: string;
  purchaseBillId: number;
  totalAmount: number;
  syncStatus: 'Pending' | 'Synced';
  wasDuplicate?: boolean;
}

export interface PurchaseBillItemView {
  id: number;
  itemId: number;
  itemName: string;
  locationId: number;
  locationCode: string;
  locationName: string;
  cost: number;
  price: number;
  quantity: number;
  discountPercentage: number;
  lineTotal: number;
}

export interface PurchaseBillView {
  id: number;
  clientRequestId?: string;
  createdAt: string;
  totalAmount: number;
  syncStatus: 'Pending' | 'Synced';
  items: PurchaseBillItemView[];
}

@Injectable({ providedIn: 'root' })
export class PurchaseBillApiService {
  private readonly apiBase = 'http://localhost:5204/api';

  constructor(private readonly http: HttpClient) {}

  getItems(): Observable<LookupItem[]> {
    return this.http.get<LookupItem[]>(`${this.apiBase}/items`);
  }

  getLocations(): Observable<LookupLocation[]> {
    return this.http.get<LookupLocation[]>(`${this.apiBase}/locations`);
  }

  createPurchaseBill(payload: PurchaseBillCreatePayload): Observable<PurchaseBillCreateResponse> {
    return this.http.post<PurchaseBillCreateResponse>(`${this.apiBase}/purchase-bill`, payload);
  }

  getPurchaseBillById(id: number): Observable<PurchaseBillView> {
    return this.http.get<PurchaseBillView>(`${this.apiBase}/purchase-bill/${id}`);
  }

  updatePurchaseBill(id: number, payload: PurchaseBillCreatePayload): Observable<PurchaseBillCreateResponse> {
    return this.http.put<PurchaseBillCreateResponse>(`${this.apiBase}/purchase-bill/${id}`, payload);
  }

  exportPurchaseBillPdf(id: number): Observable<Blob> {
    return this.http.get(`${this.apiBase}/purchase-bill/${id}/pdf`, { responseType: 'blob' });
  }
}