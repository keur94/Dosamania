import { Routes } from '@angular/router';
import { PosOrderComponent } from './pages/pos-order/pos-order';
import { DashboardComponent } from './pages/dashboard/dashboard';
import { TableManagementComponent } from './pages/table-management/table-management';
import { BillingComponent } from './pages/billing/billing';
import { DailySummaryComponent } from './pages/daily-summary/daily-summary';
import { MenuManagementComponent } from './pages/menu-management/menu-management';
import { KdsComponent } from './pages/kds/kds';
import { UserManagementComponent } from './pages/user-management/user-management';
import { UpiQrManagementComponent } from './pages/upi-qr-management/upi-qr-management';
import { authGuard, loginGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login').then(m => m.LoginComponent),
    canActivate: [loginGuard]
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'dashboard', component: DashboardComponent, canActivate: [authGuard] },
  { path: 'pos', component: PosOrderComponent, canActivate: [authGuard] },
  { path: 'tables', component: TableManagementComponent, canActivate: [authGuard] },
  { path: 'kds', component: KdsComponent, canActivate: [authGuard] },
  { path: 'billing', component: BillingComponent, canActivate: [authGuard] },
  { path: 'menu', component: MenuManagementComponent, canActivate: [authGuard] },
  { path: 'summary', component: DailySummaryComponent, canActivate: [authGuard] },
  { path: 'users', component: UserManagementComponent, canActivate: [authGuard] },
  { path: 'upi-qr', component: UpiQrManagementComponent, canActivate: [authGuard] },
  { path: '**', redirectTo: 'dashboard' }
];
