import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { LoadingService } from '../../services/loading.service';
import { DateRangeReportDto, DailyBreakdownDto, TopDishDto, ExpenseDto } from '../../models/dosamania.models';

type DatePreset = 'today' | 'yesterday' | 'week' | 'month' | 'custom';

@Component({
  selector: 'app-daily-summary',
  standalone: true,
  imports: [CommonModule, FormsModule],
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './daily-summary.component.html',
  styleUrl: './daily-summary.component.css'
})
export class DailySummaryComponent implements OnInit {
  api = inject(ApiService);
  loading = inject(LoadingService);

  // Default to today's date only!
  startDate = new Date().toISOString().slice(0, 10);
  endDate = new Date().toISOString().slice(0, 10);
  activePreset = signal<DatePreset>('today');

  // Modal state
  isExpenseModalOpen = signal<boolean>(false);
  newExpenseDesc = '';
  newExpenseAmount: number | null = null;
  newExpenseDate = new Date().toISOString().slice(0, 10);

  barColors = [
    'bg-primary', 'bg-amber-500', 'bg-blue-500', 'bg-purple-500',
    'bg-emerald-500', 'bg-teal-500', 'bg-rose-500', 'bg-indigo-500',
    'bg-orange-500', 'bg-pink-500', 'bg-cyan-500'
  ];

  report = computed(() => this.api.dateRangeReport());

  // Filter daily breakdown rows: show rows with revenue, bills, or expenses
  activeDailyRows = computed(() => {
    const r = this.report();
    if (!r?.dailyBreakdown) return [];
    return r.dailyBreakdown.filter(d => d.totalRevenue > 0 || d.totalExpenses > 0 || d.totalBills > 0);
  });

  ngOnInit(): void {
    this.loadReport();
  }

  loadReport(): void {
    this.api.loadDateRangeReport(this.startDate, this.endDate);
  }

  applyPreset(preset: DatePreset): void {
    this.activePreset.set(preset);
    const today = new Date();
    const formatDateStr = (d: Date) => d.toISOString().slice(0, 10);

    if (preset === 'today') {
      this.startDate = formatDateStr(today);
      this.endDate = formatDateStr(today);
    } else if (preset === 'yesterday') {
      const y = new Date();
      y.setDate(y.getDate() - 1);
      this.startDate = formatDateStr(y);
      this.endDate = formatDateStr(y);
    } else if (preset === 'week') {
      const w = new Date();
      w.setDate(w.getDate() - 6);
      this.startDate = formatDateStr(w);
      this.endDate = formatDateStr(today);
    } else if (preset === 'month') {
      const m = new Date(today.getFullYear(), today.getMonth(), 1);
      this.startDate = formatDateStr(m);
      this.endDate = formatDateStr(today);
    }

    this.loadReport();
  }

  onCustomDateChange(): void {
    this.activePreset.set('custom');
    this.loadReport();
  }

  getPercent(portion: number, total: number): number {
    if (!total || total <= 0) return 0;
    return Number(((portion / total) * 100).toFixed(1));
  }

  formatDate(dateStr: string): string {
    if (!dateStr) return '';
    try {
      const d = new Date(dateStr);
      return d.toLocaleDateString('en-IN', { month: 'short', day: 'numeric', year: 'numeric' });
    } catch {
      return dateStr.slice(0, 10);
    }
  }

  saveExpense(): void {
    if (!this.newExpenseDesc.trim() || !this.newExpenseAmount || this.newExpenseAmount <= 0) {
      this.api.showToast('Please enter a description and valid amount', 'error');
      return;
    }

    this.api.addExpense(this.newExpenseDesc.trim(), this.newExpenseAmount, this.newExpenseDate);
    this.newExpenseDesc = '';
    this.newExpenseAmount = null;
    this.isExpenseModalOpen.set(false);

    // Refresh report after small delay
    setTimeout(() => {
      this.loadReport();
    }, 500);
  }

  deleteExpense(id: number): void {
    if (confirm('Are you sure you want to delete this expense?')) {
      this.api.deleteExpense(id);
      setTimeout(() => {
        this.loadReport();
      }, 500);
    }
  }
}
