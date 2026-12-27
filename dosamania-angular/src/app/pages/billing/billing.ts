import { Component, inject, OnInit, computed, signal, effect, viewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';
import { UpiQrService } from '../../services/upi-qr.service';
import { AuthService } from '../../services/auth.service';
import { BillDto, OrderDto, ProductDto } from '../../models/dosamania.models';
import { matchesNormalizedSearch, normalizeSearchText } from '../../utils/search.util';

@Component({
  selector: 'app-billing',
  standalone: true,
  imports: [CommonModule, FormsModule],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './billing.component.html',
  styleUrl: './billing.component.css'
})
export class BillingComponent implements OnInit {
  api = inject(ApiService);
  loading = inject(LoadingService);
  upiQrService = inject(UpiQrService);
  auth = inject(AuthService);
  private router = inject(Router);

  readonly upiQrDialog = viewChild<ElementRef<HTMLDialogElement>>('upiQrDialog');
  upiPaymentBill = signal<BillDto | null>(null);
  upiPaymentAmount = signal<number>(0);
  isLoadingUpiQr = signal<boolean>(false);

  activeTab = signal<'unpaid' | 'paid' | 'expenses'>('unpaid');
  selectedBill = signal<BillDto | null>(null);
  selectedPendingOrder = signal<OrderDto | null>(null);

  // Date range filtering (default today)
  startDate = new Date().toISOString().slice(0, 10);
  endDate = new Date().toISOString().slice(0, 10);
  activePreset = signal<'today' | 'yesterday' | 'week' | 'all' | 'custom'>('today');

  newExpenseDesc = '';
  newExpenseAmount: number | null = null;

  // Unpaid bills already generated (ignore tables not billed for 10+ hours)
  unpaidBills = computed(() => {
    const cutoffMs = Date.now() - 10 * 60 * 60 * 1000;
    return this.api.bills().filter(b => {
      if (b.isPaid) return false;
      if (b.diningTableId) {
        const createdMs = new Date(b.createdAt.endsWith('Z') || b.createdAt.includes('+') ? b.createdAt : `${b.createdAt}Z`).getTime();
        if (createdMs <= cutoffMs) return false;
      }
      return true;
    });
  });

  // Paid bills ledger
  paidBills = computed(() => {
    return this.api.bills().filter(b => b.isPaid);
  });

  // Pending requested orders ready for bill generation (ignore tables not billed for 10+ hours)
  // Also exclude any order that already has a bill loaded so both cards never appear together.
  pendingOrders = computed(() => {
    const cutoffMs = Date.now() - 10 * 60 * 60 * 1000;
    const billedOrderIds = new Set(this.api.bills().map(b => b.orderId));
    return this.api.orders().filter(o => {
      if (o.status !== 'Completed') return false;
      if (billedOrderIds.has(o.id)) return false;
      if (o.diningTableId) {
        const createdMs = new Date(o.createdAt.endsWith('Z') || o.createdAt.includes('+') ? o.createdAt : `${o.createdAt}Z`).getTime();
        if (createdMs <= cutoffMs) return false;
      }
      return true;
    });
  });

  totalUnpaidAmount = computed(() => {
    return this.unpaidBills().reduce((sum, b) => sum + b.totalAmount, 0);
  });

  totalPaidAmount = computed(() => {
    return this.paidBills().reduce((sum, b) => sum + (b.amountReceived ?? b.totalAmount), 0);
  });

  constructor() {
    effect(() => {
      const openBill = this.selectedBill();
      const allBills = this.api.bills();
      if (!openBill) return;

      const updated = allBills.find(b => b.id === openBill.id);
      if (!updated) {
        this.closeBillModal();
      } else if (
        updated.isPaid !== openBill.isPaid ||
        updated.paymentMethod !== openBill.paymentMethod ||
        updated.totalAmount !== openBill.totalAmount ||
        updated.customerName !== openBill.customerName ||
        updated.items.length !== openBill.items.length
      ) {
        this.selectedBill.set(updated);
      }
    });

    effect(() => {
      const openOrder = this.selectedPendingOrder();
      const allOrders = this.api.orders();
      if (!openOrder) return;

      const updated = allOrders.find(o => o.id === openOrder.id && o.status === 'Completed');
      if (!updated) {
        this.closePendingOrderModal();
      } else if (updated.subtotal !== openOrder.subtotal || updated.items.length !== openOrder.items.length) {
        this.selectedPendingOrder.set(updated);
      }
    });
  }

  ngOnInit(): void {
    this.refresh();
    this.api.loadProducts();
    this.api.loadCategories();
    this.upiQrService.loadSelectedQr(true);
  }

  applyBillingPreset(preset: 'today' | 'yesterday' | 'week' | 'all' | 'custom'): void {
    this.activePreset.set(preset);
    const today = new Date();
    const formatDateStr = (d: Date) => d.toISOString().slice(0, 10);

    if (preset === 'today') {
      this.startDate = formatDateStr(today);
      this.endDate = formatDateStr(today);
    } else if (preset === 'yesterday') {
      const y = new Date();
      y.setDate(y.getDate() - 1);
      this.startDate = formatDateStr(y);
      this.endDate = formatDateStr(y);
    } else if (preset === 'week') {
      const w = new Date();
      w.setDate(w.getDate() - 6);
      this.startDate = formatDateStr(w);
      this.endDate = formatDateStr(today);
    } else if (preset === 'all') {
      this.startDate = '';
      this.endDate = '';
    }

    this.refresh();
  }

  onCustomDateChange(): void {
    this.activePreset.set('custom');
    this.refresh();
  }

  openExpensesTab(): void {
    this.activeTab.set('expenses');
    this.loadExpensesForCurrentFilter();
  }

  private loadExpensesForCurrentFilter(): void {
    if (this.startDate && this.endDate) {
      this.api.loadExpenses(this.startDate, this.endDate);
    } else {
      this.api.loadExpenses();
    }
  }

  refresh(): void {
    if (this.startDate && this.endDate) {
      this.api.loadBills(this.startDate, this.endDate);
    } else {
      this.api.loadBills();
    }
    this.api.loadOrders();
    if (this.activeTab() === 'expenses') {
      this.loadExpensesForCurrentFilter();
    }
  }

  // Settlement custom amount in Bill modal
  settleCustomAmount: number | null = null;

  // Takeaway Menu Modal state
  showTakeawayModal = signal<boolean>(false);
  takeawayMobileTab = signal<'menu' | 'cart'>('menu');
  takeawaySearch = signal<string>('');
  takeawayCategory = signal<string>('ALL');
  takeawayCustomerName = signal<string>('');
  editingTakeawayBillId = signal<number | null>(null);
  takeawayCart = signal<{ productId: number; productName: string; unitPrice: number; quantity: number }[]>([]);

  takeawaySubtotal = computed(() => {
    return this.takeawayCart().reduce((sum, item) => sum + (item.unitPrice * item.quantity), 0);
  });

  filteredTakeawayProducts = computed(() => {
    const q = normalizeSearchText(this.takeawaySearch());
    const cat = this.takeawayCategory();
    return this.api.products().filter(p => {
      if (p.isActive === false) return false;
      const matchCat = cat === 'ALL' || p.categoryName === cat;
      const matchQuery = !q || matchesNormalizedSearch(q, p.name, p.categoryName);
      return matchCat && matchQuery;
    });
  });

  onTakeawaySearch(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.takeawaySearch.set(input?.value || '');
  }

  onTakeawayCategoryChange(event: Event): void {
    const select = event.target as HTMLSelectElement;
    this.takeawayCategory.set(select?.value || 'ALL');
  }

  private prepareTakeawayModalCatalog(): void {
    if (this.api.products().length === 0) {
      this.api.loadProducts();
    }
    if (this.api.categories().length === 0) {
      this.api.loadCategories();
    }
    this.takeawaySearch.set('');
    this.takeawayCategory.set('ALL');
    this.takeawayMobileTab.set('menu');
  }

  openTakeawayModal(): void {
    this.prepareTakeawayModalCatalog();
    this.editingTakeawayBillId.set(null);
    this.takeawayCustomerName.set('');
    this.takeawayCart.set([]);
    this.showTakeawayModal.set(true);
  }

  openEditTakeawayModal(bill: BillDto): void {
    if (this.selectedBill()?.id === bill.id) {
      this.closeBillModal();
    }
    this.prepareTakeawayModalCatalog();
    this.editingTakeawayBillId.set(bill.id);
    this.takeawayCustomerName.set(bill.customerName || '');

    const mergedByProduct = new Map<number, { productId: number; productName: string; unitPrice: number; quantity: number }>();
    for (const item of bill.items ?? []) {
      if (item.productId == null) continue;
      const existing = mergedByProduct.get(item.productId);
      if (existing) {
        existing.quantity += item.quantity;
      } else {
        mergedByProduct.set(item.productId, {
          productId: item.productId,
          productName: item.productName,
          unitPrice: item.unitPrice,
          quantity: item.quantity
        });
      }
    }
    this.takeawayCart.set(Array.from(mergedByProduct.values()));
    this.showTakeawayModal.set(true);
  }

  closeTakeawayModal(): void {
    this.showTakeawayModal.set(false);
    this.editingTakeawayBillId.set(null);
  }

  addTakeawayItem(p: ProductDto): void {
    const current = this.takeawayCart();
    const existingIndex = current.findIndex(i => i.productId === p.id);
    if (existingIndex >= 0) {
      const updated = [...current];
      updated[existingIndex] = { ...updated[existingIndex], quantity: updated[existingIndex].quantity + 1 };
      this.takeawayCart.set(updated);
    } else {
      this.takeawayCart.set([...current, {
        productId: p.id,
        productName: p.name,
        unitPrice: p.price,
        quantity: 1
      }]);
    }
  }

  updateTakeawayQty(productId: number, delta: number): void {
    const current = this.takeawayCart();
    const existing = current.find(i => i.productId === productId);
    if (!existing) return;

    const newQty = existing.quantity + delta;
    if (newQty <= 0) {
      this.takeawayCart.set(current.filter(i => i.productId !== productId));
    } else {
      this.takeawayCart.set(current.map(i => i.productId === productId ? { ...i, quantity: newQty } : i));
    }
  }

  getTakeawayItemQty(productId: number): number {
    const item = this.takeawayCart().find(i => i.productId === productId);
    return item ? item.quantity : 0;
  }

  onPlaceOrUpdateTakeawayOrder(): void {
    const cart = this.takeawayCart();
    if (cart.length === 0) {
      this.api.showToast('Please add items to the takeaway order', 'error');
      return;
    }

    const items = cart.map(i => ({ productId: i.productId, quantity: i.quantity }));
    const customerName = this.takeawayCustomerName().trim() || null;
    const editingId = this.editingTakeawayBillId();

    if (editingId !== null) {
      this.api.updateTakeawayBillItems(editingId, { items, customerName }, () => {
        this.closeTakeawayModal();
      });
      return;
    }

    this.api.createDirectTakeawayBill({
      items,
      customerName,
      isPaid: false
    }, () => {
      this.closeTakeawayModal();
      this.activeTab.set('unpaid');
    });
  }

  openBillModal(bill: BillDto): void {
    this.selectedBill.set(bill);
    this.settleCustomAmount = bill.amountReceived ?? bill.totalAmount;
  }

  closeBillModal(): void {
    this.closeUpiQrModal();
    this.selectedBill.set(null);
    this.settleCustomAmount = null;
  }

  openUpiQrPayment(bill: BillDto): void {
    const effectiveAmount = this.settleCustomAmount !== null && this.settleCustomAmount > 0
      ? this.settleCustomAmount
      : bill.totalAmount;

    this.upiPaymentBill.set(bill);
    this.upiPaymentAmount.set(effectiveAmount);
    this.isLoadingUpiQr.set(true);

    this.upiQrDialog()?.nativeElement.showModal();

    this.upiQrService.fetchSelectedQr().subscribe({
      next: () => this.isLoadingUpiQr.set(false),
      error: () => this.isLoadingUpiQr.set(false)
    });
  }

  closeUpiQrModal(): void {
    const dialog = this.upiQrDialog()?.nativeElement;
    if (dialog?.open) {
      dialog.close();
      dialog.returnValue = '';
    }
    this.upiPaymentBill.set(null);
    this.isLoadingUpiQr.set(false);
  }

  confirmUpiPayment(): void {
    const bill = this.upiPaymentBill();
    if (!bill) return;
    const amount = this.upiPaymentAmount() > 0 ? this.upiPaymentAmount() : bill.totalAmount;

    this.api.payBill(bill.id, amount, 'upi');
    this.closeUpiQrModal();
    if (this.selectedBill()?.id === bill.id) {
      this.selectedBill.set(null);
      this.settleCustomAmount = null;
    }
  }

  goToUpiQrSettings(): void {
    this.closeUpiQrModal();
    this.closeBillModal();
    void this.router.navigate(['/upi-qr']);
  }

  openPendingOrderModal(order: OrderDto): void {
    this.selectedPendingOrder.set(order);
  }

  closePendingOrderModal(): void {
    this.selectedPendingOrder.set(null);
  }

  onCreateBill(orderId: number): void {
    this.api.createBill(orderId);
    if (this.selectedPendingOrder()?.id === orderId) {
      this.closePendingOrderModal();
    }
  }

  onSendToCaptain(bill: BillDto): void {
    if (confirm(`Send order for ${bill.tableName} back to Captain to add or edit dishes?`)) {
      this.api.sendBillToCaptain(bill.id, () => {
        if (this.selectedBill()?.id === bill.id) {
          this.closeBillModal();
        }
      });
    }
  }

  onReopenOrder(orderId: number): void {
    if (confirm(`Send Order #${this.padId(orderId)} back to Captain to add or edit dishes?`)) {
      this.api.reopenOrder(orderId, () => {
        if (this.selectedPendingOrder()?.id === orderId) {
          this.closePendingOrderModal();
        }
      });
    }
  }

  onPayBill(bill: BillDto, method: string = 'cash'): void {
    this.api.payBill(bill.id, bill.totalAmount, method);
    if (this.selectedBill()?.id === bill.id) {
      this.closeBillModal();
    }
  }

  onPayBillWithAmount(bill: BillDto, method: string = 'cash'): void {
    const effectiveAmount = this.settleCustomAmount !== null && this.settleCustomAmount > 0
      ? this.settleCustomAmount
      : bill.totalAmount;

    this.api.payBill(bill.id, effectiveAmount, method);
    if (this.selectedBill()?.id === bill.id) {
      this.closeBillModal();
    }
  }

  onChangePaymentMethod(bill: BillDto, method: 'cash' | 'upi', event?: Event): void {
    event?.stopPropagation();
    const current = (bill.paymentMethod || 'cash').toLowerCase();
    if (current === method) return;
    this.api.updateBillPaymentMethod(bill.id, method);
  }

  onAddExpense(): void {
    if (!this.newExpenseDesc || !this.newExpenseAmount || this.newExpenseAmount <= 0) {
      this.api.showToast('Please fill in description and amount', 'error');
      return;
    }
    this.api.addExpense(this.newExpenseDesc, this.newExpenseAmount);
    this.newExpenseDesc = '';
    this.newExpenseAmount = null;
  }

  padId(id: number): string {
    return String(id).padStart(3, '0');
  }
}
