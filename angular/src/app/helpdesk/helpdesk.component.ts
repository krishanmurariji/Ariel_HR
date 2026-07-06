import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, ConfigStateService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

interface TicketRow {
  id?: string;
  ticketNumber?: string;
  raisedById?: string;
  raisedByName?: string;
  assignedToId?: string;
  assignedToName?: string;
  departmentId?: string;
  departmentName?: string;
  subject: string;
  description: string;
  status?: string;
  resolvedAt?: string;
  resolution?: string;
  creationTime?: string;
}

interface OrgLookup { id: string; displayName: string; }
interface EmployeeItem { id: string; identityUserId?: string; fullName: string; email?: string; }

@Component({
  selector: 'app-helpdesk',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './helpdesk.component.html',
})
export class HelpdeskComponent implements OnInit {
  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  tickets: TicketRow[] = [];
  totalCount = 0;
  searchText = '';
  filterStatus = '';
  filterDeptId = '';
  loading = false;

  // ── Pagination (client-side) ────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): TicketRow[] {
    return this.tickets.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  organizations: OrgLookup[] = [];
  employees: EmployeeItem[] = [];
  currentUserId = '';

  // ── New Ticket modal ──────────────────────────────────────────────────────
  showForm = false;
  form: Partial<TicketRow> = {};

  // ── Edit Ticket modal ─────────────────────────────────────────────────────
  showEditModal = false;
  editForm: Partial<TicketRow> = {};
  editSaving = false;

  // ── Delete confirm ────────────────────────────────────────────────────────
  confirmDelete: TicketRow | null = null;

  toasts: { id: number; type: string; message: string }[] = [];
  private _toastId = 0;

  constructor(private rest: RestService, private configState: ConfigStateService, private permission: PermissionService) {}

  ngOnInit() {
    const user = this.configState.getOne('currentUser');
    this.currentUserId = user?.id || '';
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Helpdesk.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Helpdesk.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Helpdesk.Delete');
    this.loadOrganizations();
    this.loadEmployees();
    this.loadTickets();
  }

  loadOrganizations() {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/lookup' })
      .subscribe({ next: r => { this.organizations = r.items || r || []; }, error: () => {} });
  }

  loadEmployees() {
    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/employee', params: { maxResultCount: 1000 }
    }).subscribe({
      next: r => {
        this.employees = (r.items || [])
          .map((e: any) => ({ id: e.id, identityUserId: e.identityUserId, fullName: `${e.firstName} ${e.lastName}`, email: e.email }));
      },
      error: () => {}
    });
  }

  loadTickets() {
    this.loading = true;
    const params: any = {
      skipCount: 0,
      maxResultCount: 500,
      // Admin view — no raisedById filter; server returns all tickets the user has permission to see
      // Pagination is handled client-side (see `paged` getter) — fetch a large batch in one shot.
    };
    if (this.searchText) params.search = this.searchText;
    if (this.filterStatus) params.status = this.filterStatus;
    if (this.filterDeptId) params.departmentId = this.filterDeptId;

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/helpdesk', params })
      .subscribe({
        next: r => {
          this.tickets = r.items || [];
          this.totalCount = r.totalCount ?? this.tickets.length;
          this.page = 0;
          // Build status breakdown from all returned items (may exceed one page)
          this.statusBreakdown = {};
          (r.items || []).forEach((t: any) => {
            this.statusBreakdown[t.status] = (this.statusBreakdown[t.status] ?? 0) + 1;
          });
          this.loading = false;
        },
        error: () => { this.loading = false; }
      });
  }

  // ── New ticket ─────────────────────────────────────────────────────────────
  openForm() {
    this.form = { subject: '', description: '', departmentId: '', assignedToId: '' };
    this.showForm = true;
  }

  closeForm() { this.showForm = false; }

  saveNew() {
    if (!this.form.subject?.trim() || !this.form.description?.trim()) {
      this.showToast('warning', 'Subject and description are required.');
      return;
    }
    const dept = this.organizations.find(o => o.id === this.form.departmentId);
    const emp  = this.employees.find(e => e.id === this.form.assignedToId);
    const body = {
      subject:        this.form.subject,
      description:    this.form.description,
      departmentId:   this.form.departmentId || null,
      departmentName: dept?.displayName || null,
      assignedToId:   emp?.identityUserId || null,   // store ABP identity user ID
      assignedToName: emp?.fullName || null,
    };
    this.rest.request({ method: 'POST', url: '/api/app/helpdesk', body })
      .subscribe({
        next: () => { this.showForm = false; this.showToast('success', 'Ticket created.'); this.loadTickets(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Create failed.')
      });
  }

  // ── Edit ticket (modal) ────────────────────────────────────────────────────
  canModify(t: TicketRow): boolean {
    return t.status !== 'Resolved' && t.status !== 'Closed';
  }

  openEditModal(t: TicketRow) {
    // t.assignedToId is an IdentityUserId (see saveEdit/saveNew), but the "Assign To" <select>
    // options are keyed by Employee.Id — reverse-map so the dropdown pre-selects correctly.
    const assignedEmployee = this.employees.find(e => e.identityUserId === t.assignedToId);
    this.editForm = { ...t, assignedToId: assignedEmployee?.id || '' };
    this.editSaving = false;
    this.showEditModal = true;
  }

  closeEditModal() { this.showEditModal = false; }

  saveEdit() {
    if (!this.editForm.subject?.trim() || !this.editForm.description?.trim()) {
      this.showToast('warning', 'Subject and description are required.');
      return;
    }
    const dept = this.organizations.find(o => o.id === this.editForm.departmentId);
    const emp  = this.employees.find(e => e.id === this.editForm.assignedToId);
    const body = {
      subject:        this.editForm.subject,
      description:    this.editForm.description,
      departmentId:   this.editForm.departmentId || null,
      departmentName: dept?.displayName || this.editForm.departmentName || null,
      assignedToId:   emp?.identityUserId || this.editForm.assignedToId || null,   // ABP identity user ID
      assignedToName: emp?.fullName || this.editForm.assignedToName || null,
    };
    this.editSaving = true;
    this.rest.request({ method: 'PUT', url: `/api/app/helpdesk/${this.editForm.id}`, body })
      .subscribe({
        next: () => {
          this.editSaving = false;
          this.showEditModal = false;
          this.showToast('success', 'Ticket updated.');
          this.loadTickets();
        },
        error: (err: any) => {
          this.editSaving = false;
          this.showToast('error', err?.error?.error?.message || 'Update failed.');
        }
      });
  }

  // ── Delete ─────────────────────────────────────────────────────────────────
  askDelete(t: TicketRow) { this.confirmDelete = t; }

  doDelete() {
    if (!this.confirmDelete) return;
    const t = this.confirmDelete;
    this.confirmDelete = null;
    this.rest.request({ method: 'DELETE', url: `/api/app/helpdesk/${t.id}` })
      .subscribe({
        next: () => { this.showToast('success', `Ticket "${t.ticketNumber}" deleted.`); this.loadTickets(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Delete failed.')
      });
  }

  // ── Helpers ────────────────────────────────────────────────────────────────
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

  // Status counts from server response (not from paged this.tickets subset)
  statusBreakdown: Record<string, number> = {};

  get statusCounts() {
    return [
      { label: 'Open',        count: this.statusBreakdown['Open']        ?? 0, cls: 'bg-warning-subtle text-warning' },
      { label: 'In Progress', count: this.statusBreakdown['InProgress']  ?? 0, cls: 'bg-primary-subtle text-primary' },
      { label: 'Resolved',    count: this.statusBreakdown['Resolved']    ?? 0, cls: 'bg-success-subtle text-success' },
      { label: 'Closed',      count: this.statusBreakdown['Closed']      ?? 0, cls: 'bg-secondary-subtle text-secondary' },
    ];
  }
}
