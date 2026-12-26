import { Component, inject, signal, computed, HostListener } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive, Router, NavigationEnd } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs/operators';
import { SidebarComponent } from './components/sidebar/sidebar';
import { HeaderComponent } from './components/header/header';
import { AppIconComponent } from './components/app-icon/app-icon';
import { ApiService } from './services/api.service';
import { LoadingService } from './services/loading.service';
import { AuthService } from './services/auth.service';
import { NavService } from './services/nav.service';
import { ShellMetricsService } from './services/shell-metrics.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, SidebarComponent, HeaderComponent, AppIconComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class App {
  readonly api = inject(ApiService);
  readonly loading = inject(LoadingService);
  readonly auth = inject(AuthService);
  readonly nav = inject(NavService);
  readonly metrics = inject(ShellMetricsService);
  private readonly router = inject(Router);

  readonly isLoginRoute = signal<boolean>(false);
  readonly currentUrl = signal<string>('');

  readonly isAdminRouteActive = computed(() => {
    const url = this.currentUrl();
    return ['/dashboard', '/menu', '/summary', '/users', '/upi-qr'].some(p => url.startsWith(p));
  });

  constructor() {
    this.syncRoute(this.router.url);
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe((e: NavigationEnd) => {
        this.syncRoute(e.urlAfterRedirects || e.url);
        this.nav.closeMobileAdmin();
      });
  }

  @HostListener('window:keydown.escape')
  onEscape(): void {
    this.nav.closeMobileAdmin();
  }

  private syncRoute(url: string): void {
    this.currentUrl.set(url);
    this.isLoginRoute.set(url.startsWith('/login'));
  }
}
