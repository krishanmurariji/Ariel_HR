import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

export interface BranchDto {
  id: string;
  name: string;
  code: string;
  address: string;
  city: string;
  state: string;
  country: string;
  pinCode: string;
  phone: string;
  email: string;
  managerEmployeeId: string | null;
  managerName: string | null;
  isActive: boolean;
}

export interface BranchForm {
  name: string;
  code: string;
  address: string;
  city: string;
  state: string;
  country: string;
  pinCode: string;
  phone: string;
  email: string;
}

@Component({
  selector: 'app-branches',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './branches.component.html',
})
export class BranchesComponent implements OnInit {

  // ── Data ─────────────────────────────────────────────────────────────────────
  branches: BranchDto[] = [];
  loading = false;

  // ── Permissions ──────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  // ── Global search ─────────────────────────────────────────────────────────────
  globalSearch = '';

  // ── Advanced filter panel ─────────────────────────────────────────────────────
  showFilters = false;
  filters       = { name: '', code: '', city: '', country: '', status: '' };
  activeFilters = { name: '', code: '', city: '', country: '', status: '' };

  get hasActiveFilters(): boolean {
    const f = this.activeFilters;
    return !!(f.name || f.code || f.city || f.country || f.status);
  }

  // ── Pagination ───────────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;

  get paged(): BranchDto[] {
    return this.filtered.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  // ── Toasts ───────────────────────────────────────────────────────────────────
  toasts: Array<{id: number; type: 'success'|'error'; message: string}> = [];
  private toastCounter = 0;

  showToast(type: 'success'|'error', message: string): void {
    const id = ++this.toastCounter;
    this.toasts.push({id, type, message});
    setTimeout(() => this.dismissToast(id), 3500);
  }

  dismissToast(id: number): void {
    this.toasts = this.toasts.filter(t => t.id !== id);
  }

  // ── Modal ─────────────────────────────────────────────────────────────────────
  showModal  = false;
  editingId: string | null = null;
  submitted  = false;

  form: BranchForm = this.emptyForm();

  constructor(
    private rest: RestService,
    private permission: PermissionService,
  ) {}

  ngOnInit(): void {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.Branches.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.Branches.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.Branches.Delete');
    this.load();
  }

  // ── API ───────────────────────────────────────────────────────────────────────
  load(): void {
    this.loading = true;
    this.rest.request<void, { items: BranchDto[] }>({
      method: 'GET',
      url: '/api/app/branch',
      params: { maxResultCount: 200, skipCount: 0 },
    }).subscribe({
      next: res => { this.branches = res?.items || []; this.loading = false; },
      error: ()  => { this.loading = false; },
    });
  }

  // ── Filtering ─────────────────────────────────────────────────────────────────
  get filtered(): BranchDto[] {
    const g = this.globalSearch.toLowerCase().trim();
    const f = this.activeFilters;
    return this.branches.filter(b => {
      if (g && !b.name.toLowerCase().includes(g) &&
               !b.code.toLowerCase().includes(g) &&
               !(b.city || '').toLowerCase().includes(g) &&
               !(b.phone || '').toLowerCase().includes(g)) return false;
      if (f.name    && !b.name.toLowerCase().includes(f.name.toLowerCase()))    return false;
      if (f.code    && !b.code.toLowerCase().includes(f.code.toLowerCase()))    return false;
      if (f.city    && !(b.city || '').toLowerCase().includes(f.city.toLowerCase())) return false;
      if (f.country && !(b.country || '').toLowerCase().includes(f.country.toLowerCase())) return false;
      if (f.status === 'active'   && !b.isActive) return false;
      if (f.status === 'inactive' &&  b.isActive) return false;
      return true;
    });
  }

  applyFilters(): void {
    this.activeFilters = { ...this.filters };
    this.showFilters = false;
    this.page = 0;
  }

  clearFilters(): void {
    this.filters       = { name: '', code: '', city: '', country: '', status: '' };
    this.activeFilters = { name: '', code: '', city: '', country: '', status: '' };
    this.page = 0;
  }

  onSearchChange(): void {
    this.page = 0;
  }

  // ── Modal ─────────────────────────────────────────────────────────────────────
  openCreate(): void {
    this.editingId = null;
    this.form      = this.emptyForm();
    this.submitted = false;
    this.showModal = true;
  }

  openEdit(b: BranchDto): void {
    this.editingId = b.id;
    this.form = {
      name:    b.name,
      code:    b.code,
      address: b.address,
      city:    b.city,
      state:   b.state,
      country: b.country,
      pinCode: b.pinCode,
      phone:   b.phone,
      email:   b.email,
    };
    this.submitted = false;
    this.showModal = true;
  }

  closeModal(): void {
    this.showModal = false;
  }
  save(formRef: any): void {
    this.submitted = true;
    if (formRef.invalid) return;
    const sanitizedForm: BranchForm = {
      name: this.form.name?.trim() || '',
      code: this.form.code?.trim() || '',
      address: this.form.address?.trim() || '',
      city: this.form.city?.trim() || '',
      state: this.form.state?.trim() || '',
      country: this.form.country?.trim() || '',
      pinCode: this.form.pinCode?.trim() || '',
      phone: this.form.phone?.trim() || '',
      email: this.form.email?.trim() || '',
    };

    const isEdit = !!this.editingId;
    const url    = isEdit ? `/api/app/branch/${this.editingId}` : '/api/app/branch';

    this.rest.request({ method: isEdit ? 'PUT' : 'POST', url, body: sanitizedForm })
      .subscribe({
        next: () => { this.closeModal(); this.load(); this.showToast('success', isEdit ? 'Branch updated.' : 'Branch created.'); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to save branch.'),
      });
  }

  deactivate(b: BranchDto): void {
    this.rest.request({ method: 'POST', url: `/api/app/branch/${b.id}/deactivate` })
      .subscribe({
        next: () => { this.load(); this.showToast('success', `${b.name} deactivated.`); },
        error: () => this.showToast('error', 'Could not deactivate branch.'),
      });
  }

  activate(b: BranchDto): void {
    this.rest.request({ method: 'POST', url: `/api/app/branch/${b.id}/activate` })
      .subscribe({
        next: () => { this.load(); this.showToast('success', `${b.name} activated.`); },
        error: () => this.showToast('error', 'Could not activate branch.'),
      });
  }

  // ── Helpers ───────────────────────────────────────────────────────────────────
  locationLine(b: BranchDto): string {
    return [b.city, b.state, b.country].filter(Boolean).join(', ') || '—';
  }

  private emptyForm(): BranchForm {
    return { name: '', code: '', address: '', city: '', state: '',
             country: 'India', pinCode: '', phone: '', email: '' };
  }

  trackById(_: number, b: BranchDto): string { return b.id; }
}
