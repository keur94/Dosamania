import { Component, inject, OnInit, signal, effect, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';
import { ProductDto, OrderItemDto, TableDto } from '../../models/dosamania.models';

@Component({
  selector: 'app-pos-order',
  standalone: true,
  imports: [CommonModule, FormsModule],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './pos-order.component.html',
  styleUrl: './pos-order.component.css'
})
export class PosOrderComponent implements OnInit {
  api = inject(ApiService);
  loading = inject(LoadingService);
  private hostRef = inject(ElementRef<HTMLElement>);

  mobileTab = signal<'menu' | 'cart'>('menu');

  // Spacious Order Items Popup (List View with Qty & Serving Status)
  showOrderItemsPopup = signal<boolean>(false);

  // Custom Order Item Modal
  showCustomItemModal = signal<boolean>(false);
  customItemName = signal<string>('');
  customItemPrice = signal<number | null>(null);
  customItemQty = signal<number>(1);
  customItemIsParcel = signal<boolean>(false);
  customItemNote = signal<string>('');

  constructor() {
    effect(() => {
      const tableId = this.api.activeTableId();
      this.api.tables();

      setTimeout(() => {
        const key = tableId === null ? 'takeaway' : String(tableId);
        const btn = this.hostRef.nativeElement.querySelector(
          `#posTableSelectorStrip button[data-table-id="${key}"]`
        ) as HTMLElement | null;
        if (btn && typeof btn.scrollIntoView === 'function') {
          btn.scrollIntoView({ behavior: 'smooth', inline: 'nearest', block: 'nearest' });
        }
      }, 0);
    });
  }

  ngOnInit(): void {
    const tableId = this.api.activeTableId();
    if (tableId !== null) {
      this.api.loadActiveOrderForTable(tableId);
    } else {
      this.api.loadActiveTakeawayOrder();
    }
  }

  getActiveTableName(): string {
    const tid = this.api.activeTableId();
    if (tid === null) return 'Takeaway / Parcel';
    const t = this.api.tables().find(x => x.id === tid);
    return t ? t.name : `Table ${tid}`;
  }

  isTableStale(t: TableDto | null | undefined): boolean {
    if (!t?.startedAt) return false;
    const normalized = (t.startedAt.endsWith('Z') || t.startedAt.includes('+')) ? t.startedAt : `${t.startedAt}Z`;
    const d = new Date(normalized);
    if (isNaN(d.getTime())) return false;
    return Math.floor(Math.max(0, Date.now() - d.getTime()) / 60000) >= 600;
  }

  getTablePillClass(t: TableDto): string {
    const isActive = this.api.activeTableId() === t.id;
    if (isActive) return 'bg-primary text-on-primary shadow-md font-bold scale-105 border-primary';
    if (t.activeOrderId && !this.isTableStale(t)) return 'bg-amber-400 text-slate-950 font-bold border-amber-300 shadow-sm';
    return 'bg-surface border-outline-variant text-on-surface-variant hover:bg-surface-container-highest';
  }

  getItemInCartCount(productId: number): number {
    const order = this.api.currentOrder();
    if (!order) return 0;
    return order.items
      .filter(i => i.productId === productId)
      .reduce((sum, i) => sum + i.quantity, 0);
  }

  onAddItem(p: ProductDto): void {
    this.api.addItemToOrder(p.id);
  }

  onAddParcelItem(p: ProductDto): void {
    this.api.addItemToOrder(p.id, 1, undefined, true);
  }

  onDecrementProductFromMenu(p: ProductDto, event: Event): void {
    event.stopPropagation();
    const order = this.api.currentOrder();
    if (!order) return;
    const targetItem =
      order.items.find(i => i.productId === p.id && !i.isParcel) ??
      order.items.find(i => i.productId === p.id);
    if (!targetItem) return;
    this.api.adjustItemQuantity(order.id, targetItem.id, -1);
  }

  openOrderItemsPopup(): void {
    this.showOrderItemsPopup.set(true);
  }

  closeOrderItemsPopup(): void {
    this.showOrderItemsPopup.set(false);
  }

  openCustomItemModal(): void {
    this.customItemName.set('');
    this.customItemPrice.set(null);
    this.customItemQty.set(1);
    this.customItemIsParcel.set(this.api.activeTableId() === null);
    this.customItemNote.set('');
    this.showCustomItemModal.set(true);
  }

  closeCustomItemModal(): void {
    this.showCustomItemModal.set(false);
  }

  adjustCustomQty(delta: number): void {
    const next = Math.max(1, (this.customItemQty() || 1) + delta);
    this.customItemQty.set(next);
  }

  onCustomPriceChange(val: number | string | null): void {
    if (val === '' || val === null || val === undefined) {
      this.customItemPrice.set(null);
      return;
    }
    const parsed = Number(val);
    this.customItemPrice.set(Number.isNaN(parsed) ? null : parsed);
  }

  submitCustomItem(): void {
    const name = this.customItemName().trim();
    const price = this.customItemPrice();
    const qty = Math.floor(Number(this.customItemQty() || 0));

    if (!name) {
      this.api.showToast('Please enter custom item name', 'error');
      return;
    }
    if (price === null || isNaN(price) || price < 0) {
      this.api.showToast('Please enter a valid price (0 or more)', 'error');
      return;
    }
    if (!qty || qty < 1) {
      this.api.showToast('Quantity must be at least 1', 'error');
      return;
    }

    this.api.addCustomItemToOrder(
      name,
      Number(price),
      qty,
      this.customItemNote().trim() || undefined,
      this.api.activeTableId() === null ? true : this.customItemIsParcel()
    );
    this.closeCustomItemModal();
  }

  onEditNote(item: OrderItemDto): void {
    const order = this.api.currentOrder();
    if (!order) return;
    const note = prompt('Cooking instruction / note:', item.note || '');
    if (note !== null) {
      this.api.updateItemQuantity(order.id, item.id, item.quantity, note.trim() || undefined, item.isParcel);
    }
  }

  onUpdateQty(item: OrderItemDto, delta: number): void {
    const order = this.api.currentOrder();
    if (!order) return;
    this.api.adjustItemQuantity(order.id, item.id, delta);
  }

  onRemoveItem(item: OrderItemDto): void {
    const order = this.api.currentOrder();
    if (!order) return;
    this.api.removeItem(order.id, item.id);
  }

  onToggleDelivery(item: OrderItemDto): void {
    const order = this.api.currentOrder();
    if (!order) return;
    const current = item.deliveredQuantity ?? 0;
    if (item.quantity === 1) {
      const next = current >= 1 ? 0 : 1;
      this.api.updateItemDelivery(order.id, item, next);
    } else {
      const next = current >= item.quantity ? 0 : current + 1;
      this.api.updateItemDelivery(order.id, item, next);
    }
  }

  onAdjustDeliveredQty(item: OrderItemDto, delta: number, event?: Event): void {
    if (event) {
      event.stopPropagation();
    }
    const order = this.api.currentOrder();
    if (!order) return;
    const current = item.deliveredQuantity ?? 0;
    const next = Math.max(0, Math.min(item.quantity, current + delta));
    this.api.updateItemDelivery(order.id, item, next);
  }

  onMarkAllDeliveredForItem(item: OrderItemDto, event?: Event): void {
    if (event) {
      event.stopPropagation();
    }
    const order = this.api.currentOrder();
    if (!order) return;
    this.api.updateItemDelivery(order.id, item, item.quantity);
  }

  dismissMobileKeyboard(): void {
    if (typeof document !== 'undefined' && document.activeElement instanceof HTMLElement) {
      document.activeElement.blur();
    }
  }

  onTableChange(val: string | number): void {
    const tableId = val === 'takeaway' ? null : Number(val);
    this.api.setActiveTable(tableId);
  }

  onCompleteOrder(): void {
    const order = this.api.currentOrder();
    if (!order) return;
    this.showOrderItemsPopup.set(false);
    this.api.completeOrder(order.id);
  }

  padId(id: number): string {
    return String(id).padStart(3, '0');
  }

  getProductImage(p: ProductDto): string {
    if (p.imageUrl && p.imageUrl.trim()) {
      return p.imageUrl.trim();
    }
    return this.getFallbackDishImage(p);
  }

  getFallbackDishImage(p: ProductDto): string {
    const name = (p.name || '').toUpperCase();
    const cat = (p.categoryName || '').toUpperCase();

    // Specific fancy and special items
    if (name.includes('MATKA')) return '/images/dishes/matka_dosa.jpg';
    if (name.includes('SPRING ROLL') || name.includes('JINI') || name.includes('ROLL')) return '/images/dishes/spring_roll.jpg';
    if (name.includes('PANEER') || name.includes('PALAK')) return '/images/dishes/paneer_dosa.jpg';
    if (name.includes('CHEESE') || name.includes('PIZZA') || name.includes('CHIPS') || name.includes('KURKURE') || name.includes('DABELI')) return '/images/dishes/cheese_dosa.jpg';
    if (name.includes('MYSORE')) return '/images/dishes/mysore_dosa.jpg';

    // Category mappings
    if (cat.includes('SPECIAL')) return '/images/dishes/special_dosa.jpg';
    if (cat.includes('FANCY')) return '/images/dishes/cheese_dosa.jpg';
    if (cat.includes('MASALA')) return '/images/dishes/masala_dosa.jpg';
    if (cat.includes('PAPER')) return '/images/dishes/paper_dosa.jpg';
    if (cat.includes('PAV BHAJI')) return '/images/dishes/pav_bhaji.jpg';
    if (cat.includes('SOUP')) return '/images/dishes/soup.jpg';
    if (cat.includes('RICE')) return '/images/dishes/rice.jpg';
    if (cat.includes('SURTI MYSORE')) return '/images/dishes/mysore_dosa.jpg';
    if (cat.includes('CHINESE')) return '/images/dishes/chinese.jpg';
    if (cat.includes('COLD DRINKS')) return '/images/dishes/cold_drinks.jpg';
    if (cat.includes('SALAD') || cat.includes('PAPAD')) return '/images/dishes/salad_papad.jpg';

    return '/images/dishes/masala_dosa.jpg';
  }

  onImageError(event: Event, p?: ProductDto): void {
    const target = event.target as HTMLImageElement;
    if (target) {
      if (p) {
        const fallback = this.getFallbackDishImage(p);
        if (target.src !== fallback && !target.src.endsWith(fallback)) {
          target.src = fallback;
          return;
        }
      }
      target.style.display = 'none';
      const fallback = target.nextElementSibling as HTMLElement;
      if (fallback) {
        fallback.classList.remove('hidden');
        fallback.classList.add('flex');
      }
    }
  }
}
