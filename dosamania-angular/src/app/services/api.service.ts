import { Injectable, signal, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpClient, HttpContext } from '@angular/common/http';
import { EMPTY, Observable, Subject, catchError, concatMap, map, of, switchMap, tap } from 'rxjs';
import {
  TableDto, ProductDto, CategoryDto, OrderDto, OrderItemDto,
  BillDto, ExpenseDto, DailySummaryDto, DateRangeReportDto,
  CreateOrderRequest, AddOrderItemRequest, UpdateOrderItemRequest,
  PayBillRequest, UpdateBillPaymentMethodRequest, CreateExpenseRequest,
  CreateCategoryRequest, UpdateCategoryRequest,
  CreateProductRequest, UpdateProductRequest,
  DirectTakeawayBillRequest, UpdateTakeawayBillItemsRequest, PosSyncEvent
} from '../models/dosamania.models';
import { SKIP_LOADING } from '../interceptors/loading.interceptor';
import { RealtimeService } from './realtime.service';
import { matchesNormalizedSearch, normalizeSearchText } from '../utils/search.util';
import { getApiBaseUrl } from '../utils/api-url.util';

const API = getApiBaseUrl();

@Injectable({ providedIn: 'root' })
export class ApiService {
  // Signals for reactive state
  tables = signal<TableDto[]>([]);
  products = signal<ProductDto[]>([]);
  categories = signal<CategoryDto[]>([]);
  currentOrder = signal<OrderDto | null>(null);
  orders = signal<OrderDto[]>([]);
  bills = signal<BillDto[]>([]);
  expenses = signal<ExpenseDto[]>([]);
  dailySummary = signal<DailySummaryDto | null>(null);
  dateRangeReport = signal<DateRangeReportDto | null>(null);

  // UI state
  selectedCategory = signal<string>('ALL');
  searchQuery = signal<string>('');
  activeTableId = signal<number | null>(1);
  toastMessage = signal<{ text: string; type: 'success' | 'error' } | null>(null);

  // Computed
  filteredProducts = computed(() => {
    let list = this.products();
    const cat = this.selectedCategory();
    const q = normalizeSearchText(this.searchQuery());

    if (cat && cat !== 'ALL') {
      list = list.filter(p => p.categoryName === cat);
    }
    if (q) {
      list = list.filter(p => matchesNormalizedSearch(q, p.name, p.categoryName));
    }
    return list;
  });

  cartSubtotal = computed(() => {
    const order = this.currentOrder();
    return order ? order.items.reduce((sum, i) => sum + i.lineTotal, 0) : 0;
  });

  cartTax = computed(() => 0);
  cartGrandTotal = computed(() => this.cartSubtotal());

  cartItemCount = computed(() => {
    const order = this.currentOrder();
    return order ? order.items.reduce((sum, i) => sum + i.quantity, 0) : 0;
  });

  private realtime = inject(RealtimeService);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;
  private billsFilter: { startDate?: string; endDate?: string } = {};
  private lastServerOrderByTable = new Map<string, OrderDto | null>();
  private pendingOrderMutations = 0;
  private orderMutationQueue$ = new Subject<() => Observable<unknown>>();

  constructor(private http: HttpClient) {
    this.loadTables();
    this.loadProducts();
    this.loadCategories();
    this.loadOrders();
    this.loadBills();

    this.orderMutationQueue$
      .pipe(
        concatMap(task => task()),
        takeUntilDestroyed()
      )
      .subscribe();

    this.realtime.events$
      .pipe(takeUntilDestroyed())
      .subscribe(event => this.handleRealtimeEvent(event));

    this.realtime.reconnected$
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.syncTableOrderBillingSilent());
  }

  private silentContext(silent: boolean): HttpContext | undefined {
    return silent ? new HttpContext().set(SKIP_LOADING, true) : undefined;
  }

  private handleRealtimeEvent(event: PosSyncEvent): void {
    const myConnId = this.realtime.connectionId();
    const isFromOtherClient = !event.originConnectionId || !myConnId || event.originConnectionId !== myConnId;

    if (!isFromOtherClient) {
      return;
    }

    this.syncTableOrderBillingSilent(event);

    if (event.eventType === 'BillRequested') {
      const tableLabel = event.tableName || 'Takeaway';
      const orderLabel = event.orderId ? ` (Order #${String(event.orderId).padStart(3, '0')})` : '';
      this.showToast(`Bill requested for ${tableLabel}${orderLabel}`);
    } else if (event.eventType === 'OrderSentToCaptain') {
      const tableLabel = event.tableName || 'Takeaway';
      const orderLabel = event.orderId ? `Order #${String(event.orderId).padStart(3, '0')}` : 'Order';
      this.showToast(`${orderLabel} sent back to Captain (${tableLabel})`);
    }
  }

  private syncTableOrderBillingSilent(event?: PosSyncEvent): void {
    this.loadTables(true);
    this.loadOrders(undefined, true);
    this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate, true);
    if (event?.eventType === 'TransactionsReset') {
      this.loadDailySummary(undefined, true);
    }

    const activeTable = this.activeTableId();
    const curOrder = this.currentOrder();

    if (activeTable !== null) {
      const shouldReloadActiveTable =
        !event ||
        event.diningTableId === activeTable ||
        (curOrder !== null && event.orderId === curOrder.id) ||
        event.eventType === 'TablesAutoReleased' ||
        event.eventType === 'TransactionsReset';

      if (shouldReloadActiveTable) {
        this.loadActiveOrderForTable(activeTable, true);
      }
    } else {
      const shouldReloadTakeaway =
        !event ||
        event.diningTableId === null ||
        (curOrder !== null && event.orderId === curOrder.id) ||
        event.eventType === 'TransactionsReset';

      if (shouldReloadTakeaway) {
        this.loadActiveTakeawayOrder(true);
      }
    }
  }

  showToast(text: string, type: 'success' | 'error' = 'success'): void {
    if (this.toastTimer) {
      clearTimeout(this.toastTimer);
    }
    this.toastMessage.set({ text, type });
    this.toastTimer = setTimeout(() => {
      this.toastMessage.set(null);
      this.toastTimer = null;
    }, 3000);
  }

  // --- Tables ---
  loadTables(silent: boolean = false): void {
    this.http.get<TableDto[]>(`${API}/tables`, { context: this.silentContext(silent) }).subscribe({
      next: data => {
        this.tables.set(data);
        const activeId = this.activeTableId();
        if (activeId !== null && !data.some(t => t.id === activeId)) {
          const fallbackId = data.length > 0 ? data[0].id : null;
          this.setActiveTable(fallbackId);
        }
      },
      error: err => console.error('Failed to load tables', err)
    });
  }

  private productsLoaded = false;
  private productsLoading = false;
  private categoriesLoaded = false;
  private categoriesLoading = false;

  // --- Products ---
  loadProducts(force: boolean = false): void {
    if (!force && (this.productsLoaded || this.productsLoading)) {
      return;
    }
    this.productsLoading = true;
    this.http.get<ProductDto[]>(`${API}/products`).subscribe({
      next: data => {
        this.products.set(data);
        this.productsLoaded = true;
        this.productsLoading = false;
      },
      error: err => {
        this.productsLoading = false;
        console.error('Failed to load products', err);
      }
    });
  }

  loadCategories(force: boolean = false): void {
    if (!force && (this.categoriesLoaded || this.categoriesLoading)) {
      return;
    }
    this.categoriesLoading = true;
    this.http.get<CategoryDto[]>(`${API}/categories`).subscribe({
      next: data => {
        this.categories.set(data);
        this.categoriesLoaded = true;
        this.categoriesLoading = false;
      },
      error: err => {
        this.categoriesLoading = false;
        console.error('Failed to load categories', err);
      }
    });
  }

  // --- Products & Categories CRUD ---
  createCategory(req: CreateCategoryRequest): Observable<CategoryDto> {
    return this.http.post<CategoryDto>(`${API}/categories`, req).pipe(
      tap(() => {
        this.showToast('Category created successfully');
        this.loadCategories(true);
      })
    );
  }

  updateCategory(id: number, req: UpdateCategoryRequest): Observable<CategoryDto> {
    return this.http.put<CategoryDto>(`${API}/categories/${id}`, req).pipe(
      tap(() => {
        this.showToast('Category updated successfully');
        this.loadCategories(true);
        this.loadProducts(true);
      })
    );
  }

  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(`${API}/categories/${id}`).pipe(
      tap({
        next: () => {
          this.showToast('Category deleted');
          this.loadCategories(true);
        },
        error: (err) => {
          this.showToast(err.error?.message || 'Failed to delete category', 'error');
        }
      })
    );
  }

  createProduct(req: CreateProductRequest): Observable<ProductDto> {
    return this.http.post<ProductDto>(`${API}/products`, req).pipe(
      tap(() => {
        this.showToast('Dish created successfully');
        this.loadProducts(true);
        this.loadCategories(true);
      })
    );
  }

  updateProduct(id: number, req: UpdateProductRequest): Observable<ProductDto> {
    return this.http.put<ProductDto>(`${API}/products/${id}`, req).pipe(
      tap(() => {
        this.showToast('Dish updated successfully');
        this.loadProducts(true);
        this.loadCategories(true);
      })
    );
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${API}/products/${id}`).pipe(
      tap(() => {
        this.showToast('Dish deactivated');
        this.loadProducts(true);
        this.loadCategories(true);
      })
    );
  }

  selectCategory(cat: string): void {
    this.selectedCategory.set(cat);
  }

  setSearchQuery(q: string): void {
    this.searchQuery.set(q);
  }

  // --- Orders ---
  private tableKey(tableId: number | null): string {
    return tableId === null ? 'takeaway' : String(tableId);
  }

  private getTrackedOrderForTable(tableId: number | null): OrderDto | null {
    const key = this.tableKey(tableId);
    if (this.lastServerOrderByTable.has(key)) {
      return this.lastServerOrderByTable.get(key) ?? null;
    }
    const cur = this.currentOrder();
    return cur && cur.diningTableId === tableId ? cur : null;
  }

  setActiveTable(tableId: number | null): void {
    this.activeTableId.set(tableId);
    this.reloadActiveOrder(tableId);
  }

  private reloadActiveOrder(tableId: number | null, silent: boolean = false): void {
    if (tableId !== null) {
      this.loadActiveOrderForTable(tableId, silent);
    } else {
      this.loadActiveTakeawayOrder(silent);
    }
  }

  private applyLoadedActiveOrder(order: OrderDto | null, expectedTableId: number | null): void {
    this.lastServerOrderByTable.set(this.tableKey(expectedTableId), order);
    if (this.activeTableId() !== expectedTableId) {
      return;
    }
    if (this.pendingOrderMutations === 0) {
      this.currentOrder.set(order);
    }
  }

  loadActiveOrderForTable(tableId: number, silent: boolean = false): void {
    this.http.get<OrderDto | null>(`${API}/orders/table/${tableId}`, { context: this.silentContext(silent) }).subscribe({
      next: order => this.applyLoadedActiveOrder(order, tableId),
      error: () => this.applyLoadedActiveOrder(null, tableId)
    });
  }

  loadActiveTakeawayOrder(silent: boolean = false): void {
    this.http.get<OrderDto | null>(`${API}/orders/takeaway/active`, { context: this.silentContext(silent) }).subscribe({
      next: order => this.applyLoadedActiveOrder(order, null),
      error: () => this.applyLoadedActiveOrder(null, null)
    });
  }

  loadOrders(status?: string, silent: boolean = false): void {
    const url = status ? `${API}/orders?status=${status}` : `${API}/orders`;
    this.http.get<OrderDto[]>(url, { context: this.silentContext(silent) }).subscribe({
      next: data => this.orders.set(data),
      error: err => console.error('Failed to load orders', err)
    });
  }

  createOrder(tableId: number | null): void {
    const req: CreateOrderRequest = { diningTableId: tableId };
    this.http.post<OrderDto>(`${API}/orders`, req).subscribe({
      next: order => {
        this.lastServerOrderByTable.set(this.tableKey(tableId), order);
        if (this.activeTableId() === tableId && this.pendingOrderMutations === 0) {
          this.currentOrder.set(order);
        }
        this.loadTables();
        this.showToast(`Order #${order.id} created for ${order.tableName}`);
      },
      error: err => {
        this.showToast(err.error || 'Failed to create order', 'error');
      }
    });
  }

  private enqueueOrderMutation(
    targetTableId: number | null,
    factory: () => Observable<OrderDto | null>,
    onSuccess?: (result: OrderDto | null) => void,
    errorFallback: string = 'Failed to update order'
  ): void {
    this.pendingOrderMutations++;
    this.orderMutationQueue$.next(() =>
      factory().pipe(
        tap(updatedOrder => {
          this.pendingOrderMutations = Math.max(0, this.pendingOrderMutations - 1);
          this.lastServerOrderByTable.set(this.tableKey(targetTableId), updatedOrder);
          if (this.activeTableId() === targetTableId && this.pendingOrderMutations === 0) {
            this.currentOrder.set(updatedOrder);
          }
          this.loadTables(this.pendingOrderMutations > 0);
          onSuccess?.(updatedOrder);
        }),
        catchError(err => {
          this.pendingOrderMutations = Math.max(0, this.pendingOrderMutations - 1);
          this.showToast(this.extractErrorMessage(err, errorFallback), 'error');
          if (this.pendingOrderMutations === 0) {
            this.reloadActiveOrder(this.activeTableId(), true);
          }
          return EMPTY;
        })
      )
    );
  }

  addItemToOrder(productId: number, quantity: number = 1, note?: string, isParcel?: boolean): void {
    const tableId = this.activeTableId();
    // If standalone takeaway order, default isParcel = true
    const effectiveIsParcel = isParcel !== undefined ? isParcel : (tableId === null);

    this.enqueueOrderMutation(
      tableId,
      () => {
        const order = this.getTrackedOrderForTable(tableId);
        if (!order || order.diningTableId !== tableId) {
          // Create order first, then add item
          const createReq: CreateOrderRequest = { diningTableId: tableId };
          return this.http.post<OrderDto>(`${API}/orders`, createReq).pipe(
            switchMap(newOrder => {
              this.lastServerOrderByTable.set(this.tableKey(tableId), newOrder);
              const addReq: AddOrderItemRequest = { productId, quantity, note, isParcel: effectiveIsParcel };
              return this.http.post<OrderDto>(`${API}/orders/${newOrder.id}/items`, addReq);
            })
          );
        }

        const addReq: AddOrderItemRequest = { productId, quantity, note, isParcel: effectiveIsParcel };
        return this.http.post<OrderDto>(`${API}/orders/${order.id}/items`, addReq);
      },
      undefined,
      'Failed to add item'
    );
  }

  addCustomItemToOrder(customName: string, customPrice: number, quantity: number = 1, note?: string, isParcel?: boolean): void {
    const tableId = this.activeTableId();
    const effectiveIsParcel = isParcel !== undefined ? isParcel : (tableId === null);
    const trimmedName = customName.trim();

    this.enqueueOrderMutation(
      tableId,
      () => {
        const order = this.getTrackedOrderForTable(tableId);
        const addReq: AddOrderItemRequest = {
          productId: null,
          customName: trimmedName,
          customPrice,
          quantity,
          note: note?.trim() || undefined,
          isParcel: effectiveIsParcel
        };
        if (!order || order.diningTableId !== tableId) {
          const createReq: CreateOrderRequest = { diningTableId: tableId };
          return this.http.post<OrderDto>(`${API}/orders`, createReq).pipe(
            switchMap(newOrder => {
              this.lastServerOrderByTable.set(this.tableKey(tableId), newOrder);
              return this.http.post<OrderDto>(`${API}/orders/${newOrder.id}/items`, addReq);
            })
          );
        }

        return this.http.post<OrderDto>(`${API}/orders/${order.id}/items`, addReq);
      },
      () => {
        this.showToast(`Added custom item "${trimmedName}"`);
      },
      'Failed to add custom item'
    );
  }

  adjustItemQuantity(orderId: number, itemId: number, delta: number): void {
    const current = this.currentOrder();
    if (!current || current.id !== orderId) return;

    const targetItem = current.items.find(i => i.id === itemId);
    if (!targetItem) return;

    const optimisticQty = targetItem.quantity + delta;
    const updatedItems = optimisticQty <= 0
      ? current.items.filter(i => i.id !== itemId)
      : current.items.map(i =>
        i.id === itemId
          ? { ...i, quantity: optimisticQty, lineTotal: optimisticQty * i.unitPrice }
          : i
      );
    if (updatedItems.length === 0) {
      this.currentOrder.set(null);
    } else {
      const updatedSubtotal = updatedItems.reduce((sum, i) => sum + i.lineTotal, 0);
      this.currentOrder.set({
        ...current,
        items: updatedItems,
        subtotal: updatedSubtotal
      });
    }

    const tableId = this.activeTableId();
    this.enqueueOrderMutation(
      tableId,
      () => {
        const latestOrder = this.getTrackedOrderForTable(tableId);
        const latestItem = latestOrder?.id === orderId
          ? latestOrder.items.find(i => i.id === itemId)
          : undefined;
        if (!latestItem) {
          return of(latestOrder ?? null);
        }

        const nextQty = latestItem.quantity + delta;
        if (nextQty <= 0) {
          return this.http.delete<OrderDto | null>(`${API}/orders/${orderId}/items/${itemId}`);
        }

        const req: UpdateOrderItemRequest = {
          quantity: nextQty,
          note: latestItem.note || undefined,
          isParcel: latestItem.isParcel
        };
        return this.http.put<OrderDto | null>(`${API}/orders/${orderId}/items/${itemId}`, req);
      },
      undefined,
      'Failed to update item'
    );
  }

  updateItemQuantity(orderId: number, itemId: number, quantity: number, note?: string, isParcel?: boolean): void {
    const tableId = this.activeTableId();
    const req: UpdateOrderItemRequest = { quantity, note, isParcel };
    this.enqueueOrderMutation(
      tableId,
      () => this.http.put<OrderDto>(`${API}/orders/${orderId}/items/${itemId}`, req),
      undefined,
      'Failed to update item'
    );
  }

  toggleParcel(orderId: number, item: OrderItemDto): void {
    const tableId = this.activeTableId();
    let toggledToParcel = !item.isParcel;
    this.enqueueOrderMutation(
      tableId,
      () => {
        const latestOrder = this.getTrackedOrderForTable(tableId);
        const latestItem = latestOrder?.id === orderId
          ? latestOrder.items.find(i => i.id === item.id) ?? item
          : item;
        toggledToParcel = !latestItem.isParcel;
        const req: UpdateOrderItemRequest = {
          quantity: latestItem.quantity,
          note: latestItem.note || undefined,
          isParcel: toggledToParcel,
          deliveredQuantity: latestItem.deliveredQuantity
        };
        return this.http.put<OrderDto>(`${API}/orders/${orderId}/items/${item.id}`, req);
      },
      () => {
        this.showToast(toggledToParcel ? `${item.productName} marked as Parcel 🛍️` : `${item.productName} marked as Dine-In 🍽️`);
      },
      'Failed to update item'
    );
  }

  updateItemDelivery(orderId: number, item: OrderItemDto, targetDeliveredQty: number): void {
    const tableId = this.activeTableId();
    this.enqueueOrderMutation(
      tableId,
      () => {
        const latestOrder = this.getTrackedOrderForTable(tableId);
        const latestItem = latestOrder?.id === orderId
          ? latestOrder.items.find(i => i.id === item.id) ?? item
          : item;
        const clampedQty = Math.max(0, Math.min(targetDeliveredQty, latestItem.quantity));
        const req: UpdateOrderItemRequest = {
          quantity: latestItem.quantity,
          note: latestItem.note || undefined,
          isParcel: latestItem.isParcel,
          deliveredQuantity: clampedQty
        };
        return this.http.put<OrderDto>(`${API}/orders/${orderId}/items/${item.id}`, req);
      },
      (res) => {
        const deliveredItem = res?.items.find(i => i.id === item.id);
        const qty = deliveredItem?.deliveredQuantity ?? targetDeliveredQty;
        const total = deliveredItem?.quantity ?? item.quantity;
        if (qty >= total) {
          this.showToast(`${item.productName} fully delivered ✓`);
        } else if (qty > 0) {
          this.showToast(`${item.productName} marked: ${qty}/${total} delivered`);
        } else {
          this.showToast(`${item.productName} reset to pending`);
        }
      },
      'Failed to update delivery status'
    );
  }

  removeItem(orderId: number, itemId: number): void {
    const tableId = this.activeTableId();
    this.enqueueOrderMutation(
      tableId,
      () => this.http.delete<OrderDto | null>(`${API}/orders/${orderId}/items/${itemId}`),
      undefined,
      'Failed to remove item'
    );
  }

  completeOrder(orderId: number): void {
    const tableId = this.activeTableId();
    const activeTable = this.tables().find(t => t.id === tableId);
    const isReopenedTable = activeTable?.name.includes('(Reopened');

    this.enqueueOrderMutation(
      tableId,
      () => this.http.put<OrderDto>(`${API}/orders/${orderId}/complete`, {}).pipe(map(() => null)),
      () => {
        if (isReopenedTable && this.activeTableId() === tableId) {
          const available = this.tables().filter(t => t.id !== tableId);
          const fallbackId = available.length > 0 ? available[0].id : null;
          this.setActiveTable(fallbackId);
        }
        this.loadOrders();
        this.loadTables();
        this.showToast(`Order #${orderId} bill requested! Sent to Reception for payment.`);
      },
      'Failed to complete order'
    );
  }

  // --- Bills ---
  loadBills(startDate?: string, endDate?: string, silent: boolean = false): void {
    if (!silent) {
      this.billsFilter = { startDate, endDate };
    }
    let url = `${API}/bills`;
    if (startDate && endDate) {
      url += `?startDate=${startDate}&endDate=${endDate}`;
    } else if (startDate) {
      url += `?date=${startDate}`;
    }
    this.http.get<BillDto[]>(url, { context: this.silentContext(silent) }).subscribe({
      next: data => this.bills.set(data),
      error: err => console.error('Failed to load bills', err)
    });
  }

  createBill(orderId: number): void {
    this.http.post<BillDto>(`${API}/bills/${orderId}`, {}).subscribe({
      next: bill => {
        const sourceOrder = this.orders().find(o => o.id === orderId);
        const hydratedBill: BillDto = {
          ...bill,
          items: bill.items && bill.items.length > 0 ? bill.items : (sourceOrder?.items ?? [])
        };

        // Atomically replace the pending order card with the new unpaid bill card
        // so both boxes never appear side-by-side while background reloads complete.
        this.orders.update(list => list.filter(o => o.id !== orderId));
        this.bills.update(list => list.some(b => b.id === hydratedBill.id) ? list : [hydratedBill, ...list]);

        this.showToast(`Bill #${bill.id} created — ₹${bill.totalAmount.toFixed(2)}`);
        this.lastServerOrderByTable.set(this.tableKey(bill.diningTableId ?? null), null);
        this.currentOrder.set(null);
        this.loadTables(true);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate, true);
        this.loadOrders(undefined, true);
      },
      error: err => this.showToast(err.error || 'Failed to create bill', 'error')
    });
  }

  payBill(billId: number, amountReceived: number, paymentMethod: string): void {
    const req: PayBillRequest = { amountReceived, paymentMethod };
    this.http.put<BillDto>(`${API}/bills/${billId}/pay`, req).subscribe({
      next: bill => {
        this.showToast(`Bill #${bill.id} paid via ${bill.paymentMethod?.toUpperCase()}`);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        this.loadTables();
      },
      error: err => this.showToast(err.error || 'Failed to pay bill', 'error')
    });
  }

  updateBillPaymentMethod(billId: number, paymentMethod: 'cash' | 'upi', callback?: (bill: BillDto) => void): void {
    const req: UpdateBillPaymentMethodRequest = { paymentMethod };
    this.http.put<BillDto>(`${API}/bills/${billId}/payment-method`, req).subscribe({
      next: bill => {
        const billNum = String(bill.id).padStart(3, '0');
        this.showToast(`Bill #BILL-${billNum} payment mode updated to ${bill.paymentMethod?.toUpperCase()}`);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        if (callback) callback(bill);
      },
      error: err => this.showToast(this.extractErrorMessage(err, 'Failed to update payment method'), 'error')
    });
  }

  sendBillToCaptain(billId: number, callback?: (order: OrderDto) => void): void {
    this.http.post<OrderDto>(`${API}/bills/${billId}/send-to-captain`, {}).subscribe({
      next: order => {
        this.showToast(`Order #${order.id} sent back to Captain on ${order.tableName}`);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        this.loadOrders();
        this.loadTables();
        if (callback) callback(order);
      },
      error: err => this.showToast(err.error || 'Failed to send bill to captain', 'error')
    });
  }

  reopenOrder(orderId: number, callback?: (order: OrderDto) => void): void {
    this.http.post<OrderDto>(`${API}/orders/${orderId}/reopen`, {}).subscribe({
      next: order => {
        this.showToast(`Order #${order.id} sent back to Captain on ${order.tableName}`);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        this.loadOrders();
        this.loadTables();
        if (callback) callback(order);
      },
      error: err => this.showToast(err.error || 'Failed to reopen order', 'error')
    });
  }

  private extractErrorMessage(err: any, fallback: string): string {
    if (typeof err?.error === 'string' && err.error.trim()) {
      return err.error;
    }
    if (typeof err?.error?.message === 'string' && err.error.message.trim()) {
      return err.error.message;
    }
    if (typeof err?.error?.title === 'string' && err.error.title.trim()) {
      return err.error.title;
    }
    return fallback;
  }

  createDirectTakeawayBill(req: DirectTakeawayBillRequest, callback?: (bill: BillDto) => void): void {
    this.http.post<BillDto>(`${API}/bills/direct-takeaway`, req).subscribe({
      next: bill => {
        if (bill.isPaid) {
          this.showToast(`Takeaway Bill #${bill.id} settled for ₹${(bill.amountReceived ?? bill.totalAmount).toFixed(2)}`);
        } else {
          const orderNum = String(bill.orderId).padStart(3, '0');
          const billNum = String(bill.id).padStart(3, '0');
          this.showToast(`Takeaway #ORD-${orderNum} (#BILL-${billNum}) added to Need to be Paid — ₹${bill.totalAmount.toFixed(2)}`);
        }
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        this.loadOrders();
        if (callback) callback(bill);
      },
      error: err => this.showToast(this.extractErrorMessage(err, 'Failed to create takeaway order'), 'error')
    });
  }

  updateTakeawayBillItems(billId: number, req: UpdateTakeawayBillItemsRequest, callback?: (bill: BillDto) => void): void {
    this.http.put<BillDto>(`${API}/bills/${billId}/takeaway-items`, req).subscribe({
      next: bill => {
        const billNum = String(bill.id).padStart(3, '0');
        this.showToast(`Takeaway #BILL-${billNum} updated — ₹${bill.totalAmount.toFixed(2)}`);
        this.loadBills(this.billsFilter.startDate, this.billsFilter.endDate);
        this.loadOrders();
        if (callback) callback(bill);
      },
      error: err => this.showToast(this.extractErrorMessage(err, 'Failed to update takeaway order'), 'error')
    });
  }

  // --- Expenses ---
  loadExpenses(startDate?: string, endDate?: string): void {
    let url = `${API}/expenses`;
    if (startDate && endDate) {
      url += `?startDate=${startDate}&endDate=${endDate}`;
    } else if (startDate) {
      url += `?date=${startDate}`;
    }
    this.http.get<ExpenseDto[]>(url).subscribe({
      next: data => this.expenses.set(data),
      error: err => console.error('Failed to load expenses', err)
    });
  }

  addExpense(description: string, amount: number, date?: Date | string): void {
    const req: CreateExpenseRequest = { description, amount, date };
    this.http.post<ExpenseDto>(`${API}/expenses`, req).subscribe({
      next: () => {
        this.showToast('Expense recorded');
        this.loadExpenses();
      },
      error: err => this.showToast(err.error || 'Failed to add expense', 'error')
    });
  }

  deleteExpense(id: number): void {
    this.http.delete(`${API}/expenses/${id}`).subscribe({
      next: () => {
        this.showToast('Expense deleted');
        this.loadExpenses();
      },
      error: err => this.showToast(err.error || 'Failed to delete expense', 'error')
    });
  }

  // --- Reports ---
  loadDailySummary(date?: string, silent: boolean = false): void {
    const url = date ? `${API}/reports/daily?date=${date}` : `${API}/reports/daily`;
    this.http.get<DailySummaryDto>(url, { context: this.silentContext(silent) }).subscribe({
      next: data => this.dailySummary.set(data),
      error: err => console.error('Failed to load daily summary', err)
    });
  }

  loadDateRangeReport(startDate: string, endDate: string): void {
    const url = `${API}/reports/range?startDate=${startDate}&endDate=${endDate}`;
    this.http.get<DateRangeReportDto>(url).subscribe({
      next: data => this.dateRangeReport.set(data),
      error: err => console.error('Failed to load date range report', err)
    });
  }
}
