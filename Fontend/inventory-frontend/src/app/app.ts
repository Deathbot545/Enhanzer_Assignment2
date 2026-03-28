import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpTabsComponent } from './components/erp-tabs/erp-tabs.component';
import { LoadingIndicatorComponent } from './components/loading-indicator/loading-indicator.component';
import {
  LookupItem,
  LookupLocation,
  PurchaseBillApiService,
  PurchaseBillCreatePayload,
  PurchaseBillCreateResponse,
  PurchaseBillView
} from './services/purchase-bill-api.service';

type SyncState = 'Pending' | 'Synced';

interface OfflinePurchaseBillRecord {
  localId: string;
  clientRequestId: string;
  payload: PurchaseBillCreatePayload;
  status: SyncState;
  syncedBillId?: number;
  updatedAtUtc: string;
}

interface EditableBillRow {
  itemId: number;
  locationId: number;
  cost: number;
  price: number;
  quantity: number;
  discountPercentage: number;
}

@Component({
  selector: 'app-root',
  imports: [CommonModule, FormsModule, ReactiveFormsModule, ErpTabsComponent, LoadingIndicatorComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App implements OnInit, OnDestroy {
  private static readonly OFFLINE_STORAGE_KEY = 'purchase_bill_offline_queue_v1';

  private readonly fb = inject(FormBuilder);
  private readonly purchaseBillApiService = inject(PurchaseBillApiService);
  private readonly onlineHandler = () => {
    this.syncPendingBills();
  };

  items: LookupItem[] = [];
  locations: LookupLocation[] = [];
  tabs: Array<'Header' | 'Details' | 'Summary'> = ['Header', 'Details', 'Summary'];
  activeTab: 'Header' | 'Details' | 'Summary' = 'Details';
  isSaving = false;
  isLoadingBill = false;
  isExportingPdf = false;
  isSyncing = false;
  isOnline = navigator.onLine;
  submitMessage = '';
  submitError = '';
  lookupError = '';
  billIdToLoad: number | null = null;
  currentBillId: number | null = null;
  selectedRowIndex = -1;
  currentSyncStatus: SyncState = 'Synced';
  offlineRecords: OfflinePurchaseBillRecord[] = [];

  form = this.fb.group({
    createdAt: [new Date().toISOString().slice(0, 16), Validators.required],
    rows: this.fb.array([])
  });

  get rows(): FormArray {
    return this.form.get('rows') as FormArray;
  }

  get isBusy(): boolean {
    return this.isSaving || this.isLoadingBill || this.isExportingPdf || this.isSyncing;
  }

  ngOnInit(): void {
    this.offlineRecords = this.readOfflineRecords();
    this.addRow();
    this.loadLookups();
    window.addEventListener('online', this.onlineHandler);
    window.addEventListener('offline', () => {
      this.isOnline = false;
    });

    if (this.isOnline) {
      this.syncPendingBills();
    }
  }

  ngOnDestroy(): void {
    window.removeEventListener('online', this.onlineHandler);
  }

  addRow(): void {
    this.rows.push(this.fb.group({
      itemId: [null, Validators.required],
      locationId: [null, Validators.required],
      cost: [0, [Validators.required, Validators.min(0)]],
      price: [0, [Validators.required, Validators.min(0)]],
      quantity: [1, [Validators.required, Validators.min(0.01)]],
      discountPercentage: [0, [Validators.required, Validators.min(0), Validators.max(100)]]
    }));

    if (this.selectedRowIndex < 0) {
      this.selectedRowIndex = 0;
    }
  }

  removeRow(index: number): void {
    if (this.rows.length > 1) {
      this.rows.removeAt(index);

      if (this.selectedRowIndex >= this.rows.length) {
        this.selectedRowIndex = this.rows.length - 1;
      }
    }
  }

  setActiveTab(tab: string): void {
    if (tab === 'Header' || tab === 'Details' || tab === 'Summary') {
      this.activeTab = tab;
    }
  }

  selectRow(index: number): void {
    this.selectedRowIndex = index;
  }

  get totalAmountPreview(): number {
    return this.rows.controls.reduce((sum, control) => {
      const row = control.value;
      const price = Number(row.price ?? 0);
      const quantity = Number(row.quantity ?? 0);
      const discount = Number(row.discountPercentage ?? 0);
      return sum + price * quantity * (1 - discount / 100);
    }, 0);
  }

  get grossTotal(): number {
    return this.rows.controls.reduce((sum, control) => {
      const row = control.value;
      const price = Number(row.price ?? 0);
      const quantity = Number(row.quantity ?? 0);
      return sum + price * quantity;
    }, 0);
  }

  get itemDiscountTotal(): number {
    return this.rows.controls.reduce((sum, control) => {
      const row = control.value;
      const price = Number(row.price ?? 0);
      const quantity = Number(row.quantity ?? 0);
      const discount = Number(row.discountPercentage ?? 0);
      return sum + (price * quantity * discount) / 100;
    }, 0);
  }

  get totalItemsCount(): number {
    return this.rows.length;
  }

  get totalQuantityCount(): number {
    return this.rows.controls.reduce((sum, control) => {
      const row = control.value;
      return sum + Number(row.quantity ?? 0);
    }, 0);
  }

  get beforeTaxTotal(): number {
    return this.grossTotal - this.itemDiscountTotal;
  }

  get netTotal(): number {
    return this.beforeTaxTotal;
  }

  get pendingCount(): number {
    return this.offlineRecords.filter(x => x.status === 'Pending').length;
  }

  get syncedCount(): number {
    return this.offlineRecords.filter(x => x.status === 'Synced').length;
  }

  getRowMargin(rowIndex: number): number {
    const row = this.rows.at(rowIndex)?.value as {
      cost?: number;
      price?: number;
    };

    return Number(row?.price ?? 0) - Number(row?.cost ?? 0);
  }

  submit(): void {
    this.submitMessage = '';
    this.submitError = '';

    const payloadResult = this.buildPayloadResult();
    if (typeof payloadResult === 'string') {
      this.submitError = payloadResult;
      return;
    }

    const payload = payloadResult;

    if (this.currentBillId) {
      this.updateExistingBill(payload);
      return;
    }

    if (!this.isOnline) {
      this.saveOffline(payload);
      return;
    }

    this.isSaving = true;
    this.purchaseBillApiService.createPurchaseBill(payload).subscribe({
      next: response => {
        this.handleSaveSuccess(response, payload.clientRequestId ?? '', false);
      },
      error: () => {
        this.isSaving = false;
        if (!navigator.onLine) {
          this.saveOffline(payload);
        } else {
          this.submitError = 'Save failed on server. Please check API status and try again.';
        }
      }
    });
  }

  loadBillForEdit(): void {
    this.submitMessage = '';
    this.submitError = '';

    if (!this.billIdToLoad || this.billIdToLoad <= 0) {
      this.submitError = 'Enter a valid bill id.';
      return;
    }

    this.isLoadingBill = true;
    this.purchaseBillApiService.getPurchaseBillById(this.billIdToLoad).subscribe({
      next: bill => {
        this.isLoadingBill = false;
        this.populateFormFromBill(bill);
        this.currentBillId = bill.id;
        this.currentSyncStatus = bill.syncStatus;
        this.submitMessage = `Loaded purchase bill #${bill.id} for editing.`;
      },
      error: err => {
        this.isLoadingBill = false;
        this.submitError = err?.error?.message ?? 'Bill not found.';
      }
    });
  }

  clearCurrentBill(): void {
    this.currentBillId = null;
    this.currentSyncStatus = 'Synced';
    this.billIdToLoad = null;
    this.rows.clear();
    this.addRow();
    this.selectedRowIndex = 0;
    this.form.patchValue({ createdAt: new Date().toISOString().slice(0, 16) });
  }

  exportCurrentBillPdf(): void {
    this.submitMessage = '';
    this.submitError = '';

    if (!this.currentBillId) {
      this.submitError = 'Load or save a bill before exporting PDF.';
      return;
    }

    this.isExportingPdf = true;
    this.purchaseBillApiService.exportPurchaseBillPdf(this.currentBillId).subscribe({
      next: blob => {
        this.isExportingPdf = false;
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = `purchase-bill-${this.currentBillId}.pdf`;
        anchor.click();
        URL.revokeObjectURL(url);
      },
      error: () => {
        this.isExportingPdf = false;
        this.submitError = 'Failed to export PDF.';
      }
    });
  }

  syncPendingBills(): void {
    this.isOnline = navigator.onLine;
    if (!this.isOnline) {
      return;
    }

    const pending = this.offlineRecords.filter(x => x.status === 'Pending');
    if (pending.length === 0) {
      return;
    }

    this.isSyncing = true;
    let remaining = pending.length;
    pending.forEach(record => {
      this.purchaseBillApiService.createPurchaseBill(record.payload).subscribe({
        next: response => {
          const index = this.offlineRecords.findIndex(x => x.localId === record.localId);
          if (index >= 0) {
            this.offlineRecords[index] = {
              ...this.offlineRecords[index],
              status: 'Synced',
              syncedBillId: response.purchaseBillId,
              updatedAtUtc: new Date().toISOString()
            };
            this.persistOfflineRecords();
          }

          remaining--;
          if (remaining <= 0) {
            this.isSyncing = false;
          }
        },
        error: () => {
          remaining--;
          if (remaining <= 0) {
            this.isSyncing = false;
          }
        }
      });
    });
  }

  private updateExistingBill(payload: PurchaseBillCreatePayload): void {
    if (!this.currentBillId) {
      return;
    }

    this.isSaving = true;
    this.purchaseBillApiService.updatePurchaseBill(this.currentBillId, payload).subscribe({
      next: response => {
        this.isSaving = false;
        this.submitMessage = `Updated purchase bill #${response.purchaseBillId}.`;
        this.currentSyncStatus = response.syncStatus;
      },
      error: err => {
        this.isSaving = false;
        this.submitError = err?.error?.message ?? 'Failed to update purchase bill.';
      }
    });
  }

  private buildPayloadResult(): PurchaseBillCreatePayload | string {
    const value = this.form.value;

    if (!value.createdAt) {
      return 'Created date/time is required.';
    }

    const rowsValidation = this.collectValidRows();
    if (typeof rowsValidation === 'string') {
      return rowsValidation;
    }

    const validRows = rowsValidation;

    let clientRequestId: string = crypto.randomUUID();
    const duplicatePending = this.offlineRecords.find(x =>
      x.payload.createdAt === (value.createdAt ? new Date(value.createdAt).toISOString() : undefined) &&
      x.status === 'Pending');

    if (duplicatePending) {
      clientRequestId = duplicatePending.clientRequestId;
    }

    const payload: PurchaseBillCreatePayload = {
      clientRequestId,
      createdAt: value.createdAt ? new Date(value.createdAt).toISOString() : undefined,
      items: validRows
    };

    return payload;
  }

  private collectValidRows(): EditableBillRow[] | string {
    const rows = (this.form.value.rows ?? []).map(row => {
      const typedRow = row as {
        itemId?: number;
        locationId?: number;
        cost?: number;
        price?: number;
        quantity?: number;
        discountPercentage?: number;
      };

      return {
        itemId: typedRow.itemId ? Number(typedRow.itemId) : 0,
        locationId: typedRow.locationId ? Number(typedRow.locationId) : 0,
        cost: Number(typedRow.cost ?? 0),
        price: Number(typedRow.price ?? 0),
        quantity: Number(typedRow.quantity ?? 0),
        discountPercentage: Number(typedRow.discountPercentage ?? 0)
      };
    });

    const hasAnyData = (row: EditableBillRow) =>
      row.itemId > 0 || row.locationId > 0 || row.price > 0 || row.cost > 0 || row.quantity > 0 || row.discountPercentage > 0;

    const meaningfulRows = rows.filter(hasAnyData);
    if (meaningfulRows.length === 0) {
      return 'Add at least one item row before saving.';
    }

    const invalidRow = meaningfulRows.find(row =>
      row.itemId <= 0 || row.locationId <= 0 || row.quantity <= 0 || row.price < 0 || row.cost < 0 || row.discountPercentage < 0 || row.discountPercentage > 100);

    if (invalidRow) {
      return 'Fill all required item fields (item, location, quantity, price).';
    }

    return meaningfulRows;
  }

  private handleSaveSuccess(response: PurchaseBillCreateResponse, clientRequestId: string, fromSync: boolean): void {
    this.isSaving = false;
    this.currentBillId = response.purchaseBillId;
    this.currentSyncStatus = response.syncStatus;
    this.submitMessage = response.wasDuplicate
      ? `Duplicate prevented. Existing purchase bill #${response.purchaseBillId} returned.`
      : `Saved purchase bill #${response.purchaseBillId} with total ${response.totalAmount}.`;

    const existing = this.offlineRecords.find(x => x.clientRequestId === clientRequestId);
    if (existing) {
      existing.status = 'Synced';
      existing.syncedBillId = response.purchaseBillId;
      existing.updatedAtUtc = new Date().toISOString();
    } else if (fromSync) {
      this.offlineRecords.push({
        localId: crypto.randomUUID(),
        clientRequestId,
        payload: {
          clientRequestId,
          createdAt: this.form.value.createdAt ? new Date(this.form.value.createdAt).toISOString() : undefined,
          items: []
        },
        status: 'Synced',
        syncedBillId: response.purchaseBillId,
        updatedAtUtc: new Date().toISOString()
      });
    }

    this.persistOfflineRecords();
  }

  private saveOffline(payload: PurchaseBillCreatePayload): void {
    const clientRequestId = payload.clientRequestId ?? crypto.randomUUID();
    const exists = this.offlineRecords.some(x => x.clientRequestId === clientRequestId && x.status === 'Pending');

    if (!exists) {
      this.offlineRecords.push({
        localId: crypto.randomUUID(),
        clientRequestId,
        payload: { ...payload, clientRequestId },
        status: 'Pending',
        updatedAtUtc: new Date().toISOString()
      });
      this.persistOfflineRecords();
    }

    this.currentSyncStatus = 'Pending';
    this.submitMessage = 'Offline mode: bill saved locally as Pending. It will auto-sync when online.';
  }

  private populateFormFromBill(bill: PurchaseBillView): void {
    this.rows.clear();
    this.form.patchValue({
      createdAt: new Date(bill.createdAt).toISOString().slice(0, 16)
    });

    bill.items.forEach(item => {
      this.rows.push(this.fb.group({
        itemId: [item.itemId, Validators.required],
        locationId: [item.locationId, Validators.required],
        cost: [item.cost, [Validators.required, Validators.min(0)]],
        price: [item.price, [Validators.required, Validators.min(0)]],
        quantity: [item.quantity, [Validators.required, Validators.min(0.01)]],
        discountPercentage: [item.discountPercentage, [Validators.required, Validators.min(0), Validators.max(100)]]
      }));
    });

    if (this.rows.length === 0) {
      this.addRow();
    }

    this.selectedRowIndex = 0;
  }

  private readOfflineRecords(): OfflinePurchaseBillRecord[] {
    const raw = localStorage.getItem(App.OFFLINE_STORAGE_KEY);
    if (!raw) {
      return [];
    }

    try {
      const parsed = JSON.parse(raw) as OfflinePurchaseBillRecord[];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  private persistOfflineRecords(): void {
    localStorage.setItem(App.OFFLINE_STORAGE_KEY, JSON.stringify(this.offlineRecords));
  }

  private loadLookups(): void {
    this.lookupError = '';

    this.purchaseBillApiService.getItems().subscribe({
      next: items => {
        this.items = items;
      },
      error: () => {
        this.lookupError = 'Failed to load items.';
      }
    });

    this.purchaseBillApiService.getLocations().subscribe({
      next: locations => {
        this.locations = locations;
      },
      error: () => {
        this.lookupError = this.lookupError
          ? `${this.lookupError} Failed to load locations.`
          : 'Failed to load locations.';
      }
    });
  }
}
