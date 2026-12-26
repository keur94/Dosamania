import { Injectable, inject, computed } from '@angular/core';
import { ApiService } from './api.service';
import { AuthService } from './auth.service';
import { NavService, AppIconName, ShellNavItem } from './nav.service';
import { RealtimeService } from './realtime.service';

export interface QuickSearchResult {
  id: string;
  category: 'Page' | 'Table' | 'Menu' | 'Action';
  title: string;
  subtitle: string;
  icon: AppIconName;
  route?: string;
  tableId?: number | null;
  productQuery?: string;
  action?: 'toggle-theme';
  shortcutHint?: string;
}

@Injectable({ providedIn: 'root' })
export class ShellMetricsService {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly nav = inject(NavService);
  private readonly realtime = inject(RealtimeService);

  readonly occupiedTablesCount = computed(() => {
    const cutoffMs = Date.now() - 10 * 60 * 60 * 1000;
    return this.api.tables().filter(t => {
      if (!t.activeOrderId && t.status === 'Free') return false;
      if (t.startedAt) {
        const norm = t.startedAt.endsWith('Z') || t.startedAt.includes('+') ? t.startedAt : `${t.startedAt}Z`;
        const ms = new Date(norm).getTime();
        if (!isNaN(ms) && ms <= cutoffMs) return false;
      }
      return t.status !== 'Free' || !!t.activeOrderId;
    }).length;
  });

  readonly activeKdsCount = computed(() => {
    const bumped = this.nav.bumpedKdsOrderIds();
    return this.api.orders().filter(o => o.status === 'Open' && !bumped.has(o.id)).length;
  });

  readonly pendingBillingCount = computed(() => {
    const cutoffMs = Date.now() - 10 * 60 * 60 * 1000;
    const unpaid = this.api.bills().filter(b => {
      if (b.isPaid) return false;
      if (b.diningTableId) {
        const norm = b.createdAt.endsWith('Z') || b.createdAt.includes('+') ? b.createdAt : `${b.createdAt}Z`;
        if (new Date(norm).getTime() <= cutoffMs) return false;
      }
      return true;
    }).length;
    const pendingOrders = this.api.orders().filter(o => o.status === 'Completed').length;
    return unpaid + pendingOrders;
  });

  readonly accessibleNavItems = computed<ShellNavItem[]>(() =>
    this.nav.navItems.filter(item => this.auth.canAccessRoute(item.routeKey))
  );

  readonly operationsNavItems = computed<ShellNavItem[]>(() =>
    this.accessibleNavItems().filter(item => item.section === 'operations')
  );

  readonly adminNavItems = computed<ShellNavItem[]>(() =>
    this.accessibleNavItems().filter(item => item.section === 'admin')
  );

  readonly connectionStatus = computed<{
    label: string;
    tone: 'online' | 'syncing' | 'offline';
  }>(() => {
    const state = this.realtime.connectionState();
    if (state === 'connected') return { label: 'Live', tone: 'online' };
    if (state === 'connecting' || state === 'reconnecting') return { label: 'Syncing', tone: 'syncing' };
    return { label: 'Standby', tone: 'offline' };
  });

  getBadgeCount(routeKey: string): number {
    switch (routeKey) {
      case 'pos':
        return this.api.cartItemCount();
      case 'tables':
        return this.occupiedTablesCount();
      case 'kds':
        return this.activeKdsCount();
      case 'billing':
        return this.pendingBillingCount();
      default:
        return 0;
    }
  }

  getBadgeAriaLabel(routeKey: string): string {
    const count = this.getBadgeCount(routeKey);
    if (count <= 0) return '';
    switch (routeKey) {
      case 'pos':
        return `${count} items in cart`;
      case 'tables':
        return `${count} active tables`;
      case 'kds':
        return `${count} active kitchen tickets`;
      case 'billing':
        return `${count} pending bills`;
      default:
        return `${count} items`;
    }
  }

  searchAll(rawQuery: string): QuickSearchResult[] {
    const q = rawQuery.trim().toLowerCase();
    const results: QuickSearchResult[] = [];

    // 1. Matching Pages
    for (const item of this.accessibleNavItems()) {
      if (!q || item.label.toLowerCase().includes(q) || item.shortLabel.toLowerCase().includes(q)) {
        results.push({
          id: `page-${item.id}`,
          category: 'Page',
          title: item.label,
          subtitle: `Go to ${item.route}`,
          icon: item.icon,
          route: item.route,
          shortcutHint: item.shortcutHint
        });
      }
    }

    if (!q) {
      results.push({
        id: 'action-theme',
        category: 'Action',
        title: 'Toggle Light / Dark Theme',
        subtitle: 'Switch dining room & kitchen display contrast',
        icon: 'moon',
        action: 'toggle-theme'
      });
      return results.slice(0, 8);
    }

    // 2. Matching Tables
    if (this.auth.canAccessRoute('pos') || this.auth.canAccessRoute('tables')) {
      for (const table of this.api.tables()) {
        if (table.name.toLowerCase().includes(q)) {
          results.push({
            id: `table-${table.id}`,
            category: 'Table',
            title: table.name,
            subtitle: table.activeOrderId ? `Occupied · ${table.activeItemCount} items` : 'Available table',
            icon: 'tables',
            route: '/pos',
            tableId: table.id
          });
        }
      }
    }

    // 3. Matching Menu Dishes
    if (this.auth.canAccessRoute('pos')) {
      for (const product of this.api.products()) {
        if (
          product.name.toLowerCase().includes(q) ||
          product.categoryName.toLowerCase().includes(q)
        ) {
          results.push({
            id: `product-${product.id}`,
            category: 'Menu',
            title: product.name,
            subtitle: `${product.categoryName} · ₹${product.price}`,
            icon: 'menu',
            route: '/pos',
            productQuery: product.name
          });
        }
      }
    }

    // 4. Matching Actions
    if ('theme dark light mode'.includes(q)) {
      results.push({
        id: 'action-theme',
        category: 'Action',
        title: 'Toggle Light / Dark Theme',
        subtitle: 'Switch dining room & kitchen display contrast',
        icon: 'moon',
        action: 'toggle-theme'
      });
    }
    return results.slice(0, 10);
  }
}
