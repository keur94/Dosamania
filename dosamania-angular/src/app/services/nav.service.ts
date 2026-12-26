import { Injectable, signal, computed, OnDestroy } from '@angular/core';

export type AppIconName =
  | 'brand'
  | 'pos'
  | 'tables'
  | 'kds'
  | 'admin'
  | 'dashboard'
  | 'billing'
  | 'menu'
  | 'summary'
  | 'users'
  | 'search'
  | 'sun'
  | 'moon'
  | 'bell'
  | 'logout'
  | 'close'
  | 'chevron-left'
  | 'chevron-right'
  | 'panel-left'
  | 'menu-bars'
  | 'clock'
  | 'branch'
  | 'check'
  | 'alert'
  | 'keyboard'
  | 'qr-code';

export interface ShellNavItem {
  id: string;
  route: string;
  routeKey: string;
  label: string;
  shortLabel: string;
  icon: AppIconName;
  shortcutHint: string;
  shortcutKey: string;
  chordKey: string;
  section: 'operations' | 'admin';
}

export type TabletRailMode = 'rail' | 'expanded' | 'collapsed';

export interface ShiftSnapshot {
  code: string;
  name: string;
  window: string;
  clock: string;
}

const BRANCH_STORAGE_KEY = 'dosamania-active-branch';

export const SHELL_NAV_ITEMS: readonly ShellNavItem[] = [
  {
    id: 'pos',
    route: '/pos',
    routeKey: 'pos',
    label: 'POS Terminal',
    shortLabel: 'POS',
    icon: 'pos',
    shortcutHint: 'Alt+1',
    shortcutKey: '1',
    chordKey: 'p',
    section: 'operations'
  },
  {
    id: 'tables',
    route: '/tables',
    routeKey: 'tables',
    label: 'Tables & Floor',
    shortLabel: 'Tables',
    icon: 'tables',
    shortcutHint: 'Alt+2',
    shortcutKey: '2',
    chordKey: 't',
    section: 'operations'
  },
  {
    id: 'billing',
    route: '/billing',
    routeKey: 'billing',
    label: 'Billing & Cashier',
    shortLabel: 'Billing',
    icon: 'billing',
    shortcutHint: 'Alt+3',
    shortcutKey: '3',
    chordKey: 'b',
    section: 'operations'
  },
  // KDS hidden for now (replaced by Billing & Cashier in primary navigation)
  {
    id: 'dashboard',
    route: '/dashboard',
    routeKey: 'dashboard',
    label: 'Admin Overview',
    shortLabel: 'Overview',
    icon: 'dashboard',
    shortcutHint: 'Alt+4',
    shortcutKey: '4',
    chordKey: 'd',
    section: 'admin'
  },
  {
    id: 'menu',
    route: '/menu',
    routeKey: 'menu',
    label: 'Menu & Catalog',
    shortLabel: 'Menu',
    icon: 'menu',
    shortcutHint: 'Alt+5',
    shortcutKey: '5',
    chordKey: 'm',
    section: 'admin'
  },
  {
    id: 'summary',
    route: '/summary',
    routeKey: 'summary',
    label: 'Daily Summary',
    shortLabel: 'Summary',
    icon: 'summary',
    shortcutHint: 'Alt+6',
    shortcutKey: '6',
    chordKey: 's',
    section: 'admin'
  },
  {
    id: 'users',
    route: '/users',
    routeKey: 'users',
    label: 'User Management',
    shortLabel: 'Users',
    icon: 'users',
    shortcutHint: 'Alt+7',
    shortcutKey: '7',
    chordKey: 'u',
    section: 'admin'
  },
  {
    id: 'upi-qr',
    route: '/upi-qr',
    routeKey: 'upi-qr',
    label: 'UPI QR Scanners',
    shortLabel: 'UPI QR',
    icon: 'qr-code',
    shortcutHint: 'Alt+8',
    shortcutKey: '8',
    chordKey: 'q',
    section: 'admin'
  }
];

function computeShiftSnapshot(now: Date): ShiftSnapshot {
  const hour = now.getHours();
  const clock = now.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', hour12: false });

  if (hour >= 6 && hour < 12) {
    return { code: 'S1', name: 'Morning Shift', window: '06:00–12:00', clock };
  }
  if (hour >= 12 && hour < 17) {
    return { code: 'S2', name: 'Lunch Shift', window: '12:00–17:00', clock };
  }
  if (hour >= 17 && hour < 23) {
    return { code: 'S3', name: 'Dinner Shift', window: '17:00–23:00', clock };
  }
  return { code: 'S4', name: 'Late Shift', window: '23:00–06:00', clock };
}

@Injectable({ providedIn: 'root' })
export class NavService implements OnDestroy {
  readonly navItems = SHELL_NAV_ITEMS;
  readonly branches = ['Indiranagar · Main', 'Koramangala · B2', 'Jayanagar · Express'] as const;

  // Legacy mobile drawer signal preserved for backward compatibility
  readonly isSidebarOpen = signal<boolean>(false);

  // Tablet (768px-1024px) collapsible left icon rail (64px default)
  readonly tabletRailMode = signal<TabletRailMode>('rail');

  // Mobile (<768px) Admin sheet toggle
  readonly isMobileAdminOpen = signal<boolean>(false);

  // Active branch & live shift state
  readonly activeBranch = signal<string>(this.loadInitialBranch());
  private readonly nowTick = signal<Date>(new Date());
  readonly shiftSnapshot = computed<ShiftSnapshot>(() => computeShiftSnapshot(this.nowTick()));

  // KDS bumped order IDs tracked for live header/nav badge counts
  readonly bumpedKdsOrderIds = signal<Set<number>>(new Set());

  private shiftTimer: ReturnType<typeof setInterval> | null = null;

  constructor() {
    if (typeof window !== 'undefined') {
      this.shiftTimer = setInterval(() => {
        this.nowTick.set(new Date());
      }, 30000);
    }
  }

  ngOnDestroy(): void {
    if (this.shiftTimer) {
      clearInterval(this.shiftTimer);
      this.shiftTimer = null;
    }
  }

  private loadInitialBranch(): string {
    try {
      const saved = typeof localStorage !== 'undefined' ? localStorage.getItem(BRANCH_STORAGE_KEY) : null;
      if (saved && (this.branches as readonly string[]).includes(saved)) {
        return saved;
      }
    } catch {
      // Ignore storage errors
    }
    return this.branches[0];
  }

  setBranch(branch: string): void {
    this.activeBranch.set(branch);
    try {
      if (typeof localStorage !== 'undefined') {
        localStorage.setItem(BRANCH_STORAGE_KEY, branch);
      }
    } catch {
      // Ignore storage errors
    }
  }

  cycleBranch(): void {
    const idx = (this.branches as readonly string[]).indexOf(this.activeBranch());
    const next = this.branches[(idx + 1) % this.branches.length];
    this.setBranch(next);
  }

  // Tablet rail controls
  toggleTabletRailExpanded(): void {
    this.tabletRailMode.update(mode => (mode === 'expanded' ? 'rail' : 'expanded'));
  }

  toggleTabletRailVisibility(): void {
    this.tabletRailMode.update(mode => (mode === 'collapsed' ? 'rail' : 'collapsed'));
  }

  collapseToRail(): void {
    if (this.tabletRailMode() === 'expanded') {
      this.tabletRailMode.set('rail');
    }
  }

  // Mobile admin sheet controls
  toggleMobileAdmin(): void {
    this.isMobileAdminOpen.update(v => !v);
  }

  closeMobileAdmin(): void {
    this.isMobileAdminOpen.set(false);
  }

  // Legacy sidebar controls
  toggleSidebar(): void {
    this.isSidebarOpen.update(v => !v);
    this.toggleTabletRailExpanded();
  }

  openSidebar(): void {
    this.isSidebarOpen.set(true);
    this.tabletRailMode.set('expanded');
  }

  closeSidebar(): void {
    this.isSidebarOpen.set(false);
    this.collapseToRail();
    this.closeMobileAdmin();
  }

  // KDS bump helpers
  bumpKdsOrder(orderId: number): void {
    this.bumpedKdsOrderIds.update(set => {
      const next = new Set(set);
      next.add(orderId);
      return next;
    });
  }

  restoreKdsOrder(orderId: number): void {
    this.bumpedKdsOrderIds.update(set => {
      const next = new Set(set);
      next.delete(orderId);
      return next;
    });
  }
}
