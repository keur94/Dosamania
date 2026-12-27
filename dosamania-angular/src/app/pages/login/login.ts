import {
  Component,
  ChangeDetectionStrategy,
  ElementRef,
  ViewChild,
  computed,
  inject,
  signal
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { DosaInteractionState, DosaSceneComponent } from './dosa-scene/dosa-scene';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, DosaSceneComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login.component.html'
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  @ViewChild('usernameEl') usernameEl?: ElementRef<HTMLInputElement>;
  @ViewChild('passwordEl') passwordEl?: ElementRef<HTMLInputElement>;

  username = signal('');
  password = signal('');
  showPassword = signal(false);
  isLoading = signal(false);
  errorMessage = signal<string | null>(null);
  focusedField = signal<'none' | 'username' | 'password'>('none');

  readonly dosaState = computed<DosaInteractionState>(() => {
    if (this.isLoading()) return 'loading';
    if (this.errorMessage()) return 'error';
    if (this.focusedField() === 'password') return 'password';
    if (this.focusedField() === 'username') return 'typing';
    return 'idle';
  });

  togglePassword(): void {
    this.showPassword.update(v => !v);
  }

  onSubmit(): void {
    // Sync from DOM in case mobile password manager / browser autofill populated without firing 'input'
    const domUsername = this.usernameEl?.nativeElement?.value ?? '';
    const domPassword = this.passwordEl?.nativeElement?.value ?? '';
    const finalUsername = (this.username() || domUsername).trim();
    const finalPassword = (this.password() || domPassword).trim();

    if (finalUsername !== this.username()) {
      this.username.set(finalUsername);
    }
    if (finalPassword !== this.password()) {
      this.password.set(finalPassword);
    }

    if (!finalUsername || !finalPassword) {
      this.errorMessage.set('Please enter both username and password.');
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.auth.login(finalUsername, finalPassword).subscribe({
      next: (res) => {
        this.isLoading.set(false);
        const targetRoute = this.auth.getDefaultRouteForRole(res.user.role);
        this.router.navigate([targetRoute]);
      },
      error: (err) => {
        this.isLoading.set(false);
        if (err?.status === 0) {
          this.errorMessage.set('Cannot connect to Dosamania server (port 5000). Please ensure the backend API is running.');
        } else {
          const msg = err?.error?.message || 'Login failed. Please check your credentials.';
          this.errorMessage.set(msg);
        }
      }
    });
  }
}
