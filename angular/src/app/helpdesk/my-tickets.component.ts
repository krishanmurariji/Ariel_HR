import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, ConfigStateService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

interface TicketRow {
  id: string;
  ticketNumber: string;
  raisedByName: string;
  assignedToId: string;
  assignedToName: string;
  departmentName?: string;
  subject: string;
  description: string;
  status: string;
  resolution?: string;
  resolvedAt?: string;
  creationTime: string;
  // UI state
  showResolve?: boolean;
  resolutionText?: string;
}

@Component({
  selector: 'app-my-tickets',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './my-tickets.component.html',
})
export class MyTicketsComponent implements OnInit {
  tickets: TicketRow[] = [];
  totalCount = 0;
  searchText = '';
  filterStatus = '';
  loading = false;

  currentUserId = '';   // ABP identity user ID — matches assignedToId stored in tickets

  // ── Pagination (client-side) ────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): TicketRow[] {
    return this.tickets.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  toasts: { id: number; type: string; message: string }[] = [];
  private _toastId = 0;

  constructor(private rest: RestService, private configState: ConfigStateService) {}

  ngOnInit() {
    const user = this.configState.getOne('currentUser');
    this.currentUserId = user?.id || '';
    this.loadTickets();
  }

  loadTickets() {
    if (!this.currentUserId) return;
    this.loading = true;
    const params: any = {
      skipCount: 0,
      maxResultCount: 500,
      assignedToId: this.currentUserId,
      // Pagination is handled client-side (see `paged` getter) — fetch a large batch in one shot.
    };
    if (this.searchText)   params.search = this.searchText;
    if (this.filterStatus) params.status = this.filterStatus;

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/helpdesk', params })
      .subscribe({
        next: r => {
          // Server already filters by assignedToId — no client re-filter needed.
          // Re-filtering client-side caused totalCount to be wrong when server
          // returned results that failed the redundant check.
          this.tickets = (r.items || [])
            .map((t: any) => ({ ...t, showResolve: false, resolutionText: '' }));
          this.totalCount = r.totalCount ?? this.tickets.length;
          this.page = 0;
          this.loading = false;
        },
        error: () => { this.loading = false; }
      });
  }

  toggleResolve(t: TicketRow) {
    t.showResolve = !t.showResolve;
    if (!t.showResolve) t.resolutionText = '';
  }

  submitResolution(t: TicketRow) {
    if (!t.resolutionText?.trim()) {
      this.showToast('warning', 'Please enter a resolution before submitting.');
      return;
    }
    this.rest.request({
      method: 'POST',
      url: `/api/app/helpdesk/${t.id}/resolve`,
      body: { resolution: t.resolutionText }
    }).subscribe({
      next: () => {
        this.showToast('success', `Ticket "${t.ticketNumber}" marked as resolved.`);
        this.loadTickets();
      },
      error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Resolve failed.')
    });
  }

  statusClass(s: string): string {
    if (s === 'Open')       return 'bg-warning-subtle text-warning';
    if (s === 'InProgress') return 'bg-primary-subtle text-primary';
    if (s === 'Resolved')   return 'bg-success-subtle text-success';
    if (s === 'Closed')     return 'bg-secondary-subtle text-secondary';
    return '';
  }

  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._toastId;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }

  get statusCounts() {
    return [
      { label: 'Open',        count: this.tickets.filter(t => t.status === 'Open').length,        cls: 'bg-warning-subtle text-warning' },
      { label: 'In Progress', count: this.tickets.filter(t => t.status === 'InProgress').length,  cls: 'bg-primary-subtle text-primary' },
      { label: 'Resolved',    count: this.tickets.filter(t => t.status === 'Resolved').length,    cls: 'bg-success-subtle text-success' },
      { label: 'Closed',      count: this.tickets.filter(t => t.status === 'Closed').length,      cls: 'bg-secondary-subtle text-secondary' },
    ];
  }
}
