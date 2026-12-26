import {
  Component,
  ChangeDetectionStrategy,
  ElementRef,
  HostListener,
  inject,
  signal,
  computed,
  viewChild
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, NavigationEnd, RouterLink } from '@angular/router';
import { filter } from 'rxjs/operators';
import { ApiService } from '../../services/api.service';
import { ThemeService } from '../../services/theme.service';
import { NavService } from '../../services/nav.service';
import { AuthService } from '../../services/auth.service';
import { ShellMetricsService, QuickSearchResult } from '../../services/shell-metrics.service';
import { AppIconComponent } from '../app-icon/app-icon';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './header.component.html',
  styleUrl: './header.component.css'
})
export class HeaderComponent {
  readonly api = inject(ApiService);
  readonly theme = inject(ThemeService);
  readonly nav = inject(NavService);
  readonly auth = inject(AuthService);
  readonly metrics = inject(ShellMetricsService);
  private readonly router = inject(Router);
  private readonly hostRef = inject(ElementRef<HTMLElement>);

  readonly desktopSearchInput = viewChild<ElementRef<HTMLInputElement>>('desktopSearchInput');

  readonly isPosRoute = signal<boolean>(false);
  readonly showMobileSearch = signal<boolean>(false);
  readonly pageTitle = signal<string>('Overview');

  readonly quickSearchText = signal<string>('');
  readonly isQuickSearchOpen = signal<boolean>(false);
  readonly highlightedIndex = signal<number>(0);

  readonly quickSearchResults = computed<QuickSearchResult[]>(() =>
    this.metrics.searchAll(this.quickSearchText())
  );

  constructor() {
    this.updateRoute(this.router.url);
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe((e: NavigationEnd) => {
        this.updateRoute(e.urlAfterRedirects || e.url);
      });
  }

  private updateRoute(url: string): void {
    const isPos = url.startsWith('/pos');
    this.isPosRoute.set(isPos);
    if (isPos) this.pageTitle.set('POS Terminal');
    else if (url.startsWith('/tables')) this.pageTitle.set('Floor & Tables');
    else if (url.startsWith('/kds')) this.pageTitle.set('Kitchen Display');
    else if (url.startsWith('/billing')) this.pageTitle.set('Billing');
    else if (url.startsWith('/menu')) this.pageTitle.set('Menu');
    else if (url.startsWith('/summary')) this.pageTitle.set('Daily Summary');
    else if (url.startsWith('/users')) this.pageTitle.set('Users');
    else if (url.startsWith('/upi-qr')) this.pageTitle.set('UPI QR Scanners');
    else this.pageTitle.set('Admin Overview');

    this.showMobileSearch.set(false);
    this.isQuickSearchOpen.set(false);
    if (isPos) {
      this.quickSearchText.set(this.api.searchQuery());
    }
  }

  @HostListener('window:keydown', ['$event'])
  onGlobalKeydown(event: KeyboardEvent): void {
    const target = event.target as HTMLElement | null;
    const isEditing =
      !!target &&
      (target.tagName === 'INPUT' ||
        target.tagName === 'TEXTAREA' ||
        target.tagName === 'SELECT' ||
        target.isContentEditable);

    // Ctrl+K / Cmd+K focuses desktop quick-search bar
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
      const input = this.desktopSearchInput()?.nativeElement;
      if (input && input.offsetParent !== null) {
        event.preventDefault();
        input.focus();
        input.select();
        this.isQuickSearchOpen.set(true);
        this.highlightedIndex.set(0);
      }
      return;
    }

    if (isEditing) return;

    // Alt+1 .. Alt+9 navigate directly to accessible routes
    if (event.altKey && !event.ctrlKey && !event.metaKey && /^[1-9]$/.test(event.key)) {
      const match = this.nav.navItems.find(item => item.shortcutKey === event.key);
      if (match && this.auth.canAccessRoute(match.routeKey)) {
        event.preventDefault();
        void this.router.navigate([match.route]);
      }
    }
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    const target = event.target as Node | null;
    const wrapper = this.hostRef.nativeElement.querySelector('#quickSearchWrapper');
    if (wrapper && target && !wrapper.contains(target)) {
      this.isQuickSearchOpen.set(false);
    }
  }

  toggleMobileSearch(): void {
    this.showMobileSearch.update(v => !v);
  }

  onSearchInput(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    if (!input) return;
    this.api.setSearchQuery(input.value);
    this.quickSearchText.set(input.value);
  }

  onDesktopQuickSearchInput(event: Event): void {
    const input = event.target as HTMLInputElement | null;
    if (!input) return;
    const val = input.value;
    this.quickSearchText.set(val);
    this.highlightedIndex.set(0);
    if (this.isPosRoute()) {
      this.api.setSearchQuery(val);
    } else {
      this.isQuickSearchOpen.set(true);
    }
  }

  openQuickSearch(): void {
    if (!this.isPosRoute() || this.quickSearchText().trim().length > 0) {
      this.isQuickSearchOpen.set(true);
    }
    this.highlightedIndex.set(0);
  }

  onQuickSearchKeydown(event: KeyboardEvent): void {
    const results = this.quickSearchResults();
    if (event.key === 'Escape') {
      this.isQuickSearchOpen.set(false);
      (event.target as HTMLInputElement | null)?.blur();
      return;
    }

    if (!this.isQuickSearchOpen() || results.length === 0) {
      if (event.key === 'ArrowDown' && results.length > 0) {
        this.isQuickSearchOpen.set(true);
        this.highlightedIndex.set(0);
        event.preventDefault();
      }
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.highlightedIndex.update(i => (i + 1) % results.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.highlightedIndex.update(i => (i - 1 + results.length) % results.length);
    } else if (event.key === 'Enter') {
      const selected = results[this.highlightedIndex()];
      if (selected) {
        event.preventDefault();
        this.executeQuickResult(selected);
      }
    }
  }

  executeQuickResult(result: QuickSearchResult): void {
    this.isQuickSearchOpen.set(false);
    if (result.action === 'toggle-theme') {
      this.theme.toggleTheme();
      return;
    }
    if (result.tableId !== undefined) {
      this.api.setActiveTable(result.tableId);
    }
    if (result.productQuery !== undefined) {
      this.api.setSearchQuery(result.productQuery);
      this.quickSearchText.set(result.productQuery);
    } else if (result.route && result.route !== '/pos') {
      this.quickSearchText.set('');
    }
    if (result.route) {
      void this.router.navigate([result.route]);
    }
  }

  clearSearch(inputEl?: HTMLInputElement): void {
    this.api.setSearchQuery('');
    this.quickSearchText.set('');
    this.isQuickSearchOpen.set(false);
    if (inputEl) {
      inputEl.blur();
    }
  }

  dismissKeyboard(inputEl?: HTMLInputElement): void {
    if (inputEl) {
      inputEl.blur();
    } else if (typeof document !== 'undefined' && document.activeElement instanceof HTMLElement) {
      document.activeElement.blur();
    }
  }
}
