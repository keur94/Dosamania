import { Component, ChangeDetectionStrategy, inject, HostListener } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';
import { NavService } from '../../services/nav.service';
import { AuthService } from '../../services/auth.service';
import { ThemeService } from '../../services/theme.service';
import { ShellMetricsService } from '../../services/shell-metrics.service';
import { AppIconComponent } from '../app-icon/app-icon';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.css'
})
export class SidebarComponent {
  private readonly router = inject(Router);
  readonly nav = inject(NavService);
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeService);
  readonly metrics = inject(ShellMetricsService);

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe(() => this.close());
  }

  @HostListener('window:keydown.escape')
  onEscape(): void {
    if (this.nav.tabletRailMode() === 'expanded') {
      this.nav.collapseToRail();
    }
  }

  toggle(): void {
    this.nav.toggleSidebar();
  }

  close(): void {
    this.nav.closeSidebar();
  }

  logout(): void {
    this.close();
    this.auth.logout();
  }
}
