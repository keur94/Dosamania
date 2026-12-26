import { Component, ChangeDetectionStrategy, OnInit, OnDestroy, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { NavService } from '../../services/nav.service';
import { OrderDto } from '../../models/dosamania.models';
import { AppIconComponent } from '../../components/app-icon/app-icon';

type KdsFilter = 'all' | 'urgent' | 'dinein' | 'takeaway';

interface KdsTicket {
  order: OrderDto;
  elapsedMinutes: number;
  elapsedSeconds: number;
  elapsedFormatted: string;
  urgency: 'ontime' | 'warning' | 'delayed';
  urgencyLabel: string;
  isBumped: boolean;
}

@Component({
  selector: 'app-kds',
  standalone: true,
  imports: [CommonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex-1 min-h-0 w-full flex flex-col overflow-hidden'
  },
  templateUrl: './kds.component.html'
})
export class KdsComponent implements OnInit, OnDestroy {
  readonly api = inject(ApiService);
  readonly nav = inject(NavService);

  readonly activeFilter = signal<KdsFilter>('all');
  readonly showBumped = signal<boolean>(false);
  private readonly nowMs = signal<number>(Date.now());
  private tickTimer: ReturnType<typeof setInterval> | null = null;

  readonly tickets = computed<KdsTicket[]>(() => {
    const now = this.nowMs();
    const bumpedSet = this.nav.bumpedKdsOrderIds();
    const openOrders = this.api.orders().filter(o => o.status === 'Open');

    return openOrders
      .map(order => {
        const raw = order.createdAt || '';
        const normalized = raw.endsWith('Z') || raw.includes('+') ? raw : `${raw}Z`;
        const createdMs = new Date(normalized).getTime();
        const diffSec = isNaN(createdMs) ? 0 : Math.max(0, Math.floor((now - createdMs) / 1000));
        const mins = Math.floor(diffSec / 60);
        const secs = diffSec % 60;
        const elapsedFormatted = `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;

        let urgency: 'ontime' | 'warning' | 'delayed' = 'ontime';
        let urgencyLabel = 'On Time';
        if (mins >= 15) {
          urgency = 'delayed';
          urgencyLabel = 'SLA Delayed';
        } else if (mins >= 8) {
          urgency = 'warning';
          urgencyLabel = 'Preparing';
        }

        return {
          order,
          elapsedMinutes: mins,
          elapsedSeconds: secs,
          elapsedFormatted,
          urgency,
          urgencyLabel,
          isBumped: bumpedSet.has(order.id)
        };
      })
      .sort((a, b) => b.elapsedSeconds - a.elapsedSeconds);
  });

  readonly activeTicketsCount = computed(() =>
    this.tickets().filter(t => !t.isBumped).length
  );

  readonly urgentTicketsCount = computed(() =>
    this.tickets().filter(t => !t.isBumped && t.urgency === 'delayed').length
  );

  readonly bumpedTicketsCount = computed(() =>
    this.tickets().filter(t => t.isBumped).length
  );

  readonly filteredTickets = computed(() => {
    const filter = this.activeFilter();
    const includeBumped = this.showBumped();

    return this.tickets().filter(t => {
      if (!includeBumped && t.isBumped) return false;
      if (includeBumped && !t.isBumped) return false;

      if (filter === 'urgent') return t.urgency === 'delayed';
      if (filter === 'dinein') return t.order.diningTableId !== null;
      if (filter === 'takeaway') return t.order.diningTableId === null;
      return true;
    });
  });

  ngOnInit(): void {
    this.api.loadOrders();
    this.tickTimer = setInterval(() => {
      this.nowMs.set(Date.now());
    }, 1000);
  }

  ngOnDestroy(): void {
    if (this.tickTimer) {
      clearInterval(this.tickTimer);
      this.tickTimer = null;
    }
  }

  bumpTicket(ticket: KdsTicket): void {
    this.nav.bumpKdsOrder(ticket.order.id);
    this.api.showToast(`Ticket #${this.padId(ticket.order.id)} marked ready`);
  }

  restoreTicket(ticket: KdsTicket): void {
    this.nav.restoreKdsOrder(ticket.order.id);
    this.api.showToast(`Ticket #${this.padId(ticket.order.id)} recalled to kitchen`);
  }

  refresh(): void {
    this.api.loadOrders();
  }

  padId(id: number): string {
    return String(id).padStart(3, '0');
  }
}
