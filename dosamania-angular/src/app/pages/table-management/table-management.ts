import { Component, inject, OnInit, OnDestroy, computed, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';
import { TableDto } from '../../models/dosamania.models';

export interface TableLayoutConfig {
  x: number;
  y: number;
  shape: 'round' | 'square' | 'rect';
  seats: number;
}

const DEFAULT_LAYOUT: Record<number, TableLayoutConfig> = {
  1:  { x: 12, y: 22, shape: 'square', seats: 4 },
  2:  { x: 28, y: 22, shape: 'square', seats: 4 },
  3:  { x: 44, y: 22, shape: 'square', seats: 4 },
  4:  { x: 60, y: 22, shape: 'round',  seats: 2 },
  5:  { x: 74, y: 22, shape: 'round',  seats: 2 },
  6:  { x: 12, y: 52, shape: 'square', seats: 4 },
  7:  { x: 28, y: 52, shape: 'square', seats: 4 },
  8:  { x: 44, y: 52, shape: 'square', seats: 4 },
  9:  { x: 62, y: 52, shape: 'rect',   seats: 6 },
  10: { x: 80, y: 52, shape: 'rect',   seats: 6 },
  11: { x: 12, y: 80, shape: 'round',  seats: 2 },
  12: { x: 28, y: 80, shape: 'round',  seats: 2 },
  13: { x: 44, y: 80, shape: 'square', seats: 4 },
  14: { x: 60, y: 80, shape: 'square', seats: 4 },
};

@Component({
  selector: 'app-table-management',
  standalone: true,
  imports: [CommonModule],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './table-management.component.html',
  styleUrl: './table-management.component.css'
})
export class TableManagementComponent implements OnInit, OnDestroy {
  api = inject(ApiService);
  router = inject(Router);
  loading = inject(LoadingService);

  currentTime = signal<number>(Date.now());
  private timerInterval: ReturnType<typeof setInterval> | null = null;

  activeTimedTables = computed(() => {
    this.currentTime();
    return this.api.tables().filter(t => {
      if (this.isTableEffectivelyFree(t)) return false;
      return !!t.startedAt;
    });
  });

  freeTablesCount = computed(() => {
    return this.api.tables().filter(t => this.isTableEffectivelyFree(t)).length;
  });

  occupiedTablesCount = computed(() => {
    return this.api.tables().filter(t => !this.isTableEffectivelyFree(t)).length;
  });

  ngOnInit(): void {
    this.api.loadTables();
    this.timerInterval = setInterval(() => {
      this.currentTime.set(Date.now());
    }, 10000);
  }

  ngOnDestroy(): void {
    if (this.timerInterval) {
      clearInterval(this.timerInterval);
    }
  }

  parseDate(d: string | null | undefined): Date | null {
    if (!d) return null;
    let s = d.trim();
    if (!s.endsWith('Z') && !s.includes('+')) {
      s += 'Z';
    }
    const dt = new Date(s);
    return isNaN(dt.getTime()) ? null : dt;
  }

  isTableEffectivelyFree(t: TableDto): boolean {
    if (t.status === 'Free') return true;
    if (t.startedAt) {
      const mins = this.getTableElapsedMinutes(t.startedAt);
      if (mins >= 600) return true;
    }
    return false;
  }

  getTableElapsedMinutes(startedAt?: string | null): number {
    const started = this.parseDate(startedAt);
    if (!started) return 0;
    const now = this.currentTime();
    return Math.max(0, Math.floor((now - started.getTime()) / 60000));
  }

  getTableElapsedTime(startedAt?: string | null): string {
    const mins = this.getTableElapsedMinutes(startedAt);
    if (mins < 1) return '< 1m';
    if (mins < 60) return `${mins}m`;
    const hrs = Math.floor(mins / 60);
    const remMins = mins % 60;
    return remMins > 0 ? `${hrs}h ${remMins}m` : `${hrs}h`;
  }

  getTableDurationFormatted(startedAt?: string | null): string {
    return this.getTableElapsedTime(startedAt);
  }

  getTableStartTimeFormatted(startedAt?: string | null): string {
    const d = this.parseDate(startedAt);
    if (!d) return '';
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  getTimerSeverity(startedAt?: string | null): 'normal' | 'moderate' | 'long' {
    const mins = this.getTableElapsedMinutes(startedAt);
    if (mins >= 60) return 'long';
    if (mins >= 35) return 'moderate';
    return 'normal';
  }

  getTableConfig(tableId: number): TableLayoutConfig {
    if (DEFAULT_LAYOUT[tableId]) {
      return DEFAULT_LAYOUT[tableId];
    }
    const table = this.api.tables().find(t => t.id === tableId);
    if (table && table.name.includes('(Reopened')) {
      const match = table.name.match(/\d+/);
      if (match) {
        const origId = parseInt(match[0], 10);
        const origCfg = DEFAULT_LAYOUT[origId];
        if (origCfg) {
          const reopenedNumMatch = table.name.match(/\(Reopened\s+(\d+)\)/);
          const suffixNum = reopenedNumMatch ? parseInt(reopenedNumMatch[1], 10) : 1;
          const offset = suffixNum * 5;
          return {
            x: Math.min(origCfg.x + offset, 92),
            y: Math.min(origCfg.y + offset, 90),
            shape: origCfg.shape,
            seats: origCfg.seats
          };
        }
      }
    }
    return { x: 50, y: 50, shape: 'square', seats: 4 };
  }

  onTableClick(t: TableDto): void {
    this.goToPOS(t.id);
  }

  goToPOS(tableId: number): void {
    this.api.setActiveTable(tableId);
    this.router.navigate(['/pos']);
  }

  padId(id: number): string {
    return String(id).padStart(3, '0');
  }
}
