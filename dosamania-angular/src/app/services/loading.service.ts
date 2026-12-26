import { Injectable, signal, computed } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoadingService {
  private _loadingCount = signal(0);
  private _loadingText = signal('Fetching details...');

  isLoading = computed(() => this._loadingCount() > 0);
  loadingText = computed(() => this._loadingText());

  show(text: string = 'Fetching details...'): void {
    this._loadingText.set(text);
    this._loadingCount.update(c => c + 1);
  }

  hide(): void {
    this._loadingCount.update(c => Math.max(0, c - 1));
  }
}
