import { Component, inject, OnInit, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css'
})
export class DashboardComponent implements OnInit {
  api = inject(ApiService);
  loading = inject(LoadingService);
  summary = this.api.dailySummary;
  recentOrders = computed(() => {
    const todayPrefix = new Date().toISOString().slice(0, 10);
    return this.api.orders()
      .filter(o => (o.createdAt || '').slice(0, 10) === todayPrefix)
      .slice(0, 8);
  });
  todayDateStr = new Date().toLocaleDateString('en-IN', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' });
  catColors = ['bg-primary', 'bg-amber-500', 'bg-blue-400', 'bg-purple-400'];

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    this.api.loadDailySummary();
    this.api.loadOrders();
    this.api.loadTables();
  }

  getActiveTablesCount(): number {
    return this.api.tables().filter(t => t.status !== 'Free').length;
  }

  padId(id: number): string {
    return String(id).padStart(3, '0');
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'Open': return 'bg-amber-400 text-slate-950 font-bold border border-amber-300 shadow-sm';
      case 'Completed': return 'bg-primary-container text-on-primary-container';
      case 'Closed': return 'bg-surface-container-high text-on-surface-variant';
      default: return 'bg-surface-container-high text-on-surface-variant';
    }
  }

  getCatPercent(revenue: number): number {
    const total = this.summary()?.categoryBreakdown?.reduce((s, c) => s + c.revenue, 0) || 1;
    return (revenue / total) * 100;
  }
}
