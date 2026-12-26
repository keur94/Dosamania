import { inject } from '@angular/core';
import { CanActivateFn, Router, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = (
  route: ActivatedRouteSnapshot,
  state: RouterStateSnapshot
) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // If not authenticated or JWT token expired, redirect to login
  if (!authService.ensureValidSession() || !authService.isAuthenticated()) {
    router.navigate(['/login']);
    return false;
  }

  // Get current path
  const path = route.routeConfig?.path || '';
  if (!path) return true;

  // Check role-based permission
  if (!authService.canAccessRoute(path)) {
    // Redirect to user's permitted landing page
    const defaultRoute = authService.getDefaultRouteForRole();
    router.navigate([defaultRoute]);
    return false;
  }

  return true;
};

export const loginGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // If already authenticated with a valid non-expired token, redirect to role's landing page
  if (authService.ensureValidSession() && authService.isAuthenticated()) {
    const defaultRoute = authService.getDefaultRouteForRole();
    router.navigate([defaultRoute]);
    return false;
  }

  return true;
};
