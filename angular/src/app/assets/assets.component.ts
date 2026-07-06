import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

export interface AssetForm {
  name: string;
  assetCode: string;
  category: string;
  brand: string;
  model: string;
  serialNumber: string;
  purchasePrice: number;
  purchaseDate: string;
  notes: string;
  status: string;
}

@Component({
  selector: 'app-assets',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './assets.component.html',
})
export class AssetsComponent implements OnInit {
  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  assets: any[] = [];
  filter = ''; catFilter = ''; statusFilter = '';

  // ── Pagination ───────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): any[] {
    return this.assets.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  showForm = false;
  submitted = false;
  today = new Date().toISOString().split('T')[0];
  editingAsset: any = null;
  assignAsset: any = null;
  assignEmployeeId = ''; assignNotes = '';

  // ── Employees for assign dropdown ────────────────────────────────────────
  employees: any[] = [];
  private empLoaded = false;

  // ── Toasts ──────────────────────────────────────────────────────────────────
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

  categories = ['Laptop', 'Mobile', 'Monitor', 'Keyboard', 'Mouse', 'Furniture', 'Vehicle', 'Other'];
  form: AssetForm = this.emptyForm();

  constructor(private rest: RestService, private permission: PermissionService) {}
  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.Assets.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.Assets.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.Assets.Delete');
    this.load();
  }

  load() {
    const params: any = { maxResultCount: 200 };
    if (this.filter) params.filter = this.filter;
    if (this.catFilter) params.category = this.catFilter;
    if (this.statusFilter) params.status = this.statusFilter;
    this.page = 0;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/asset', params }).subscribe(r => this.assets = r.items || []);
  }

  openForm() {
    this.editingAsset = null;
    this.form = this.emptyForm();
    this.submitted = false;
    this.showForm = true;
  }

  openEdit(a: any) {
    this.editingAsset = a;
    this.form = {
      name: a.name,
      assetCode: a.assetCode,
      category: a.category,
      brand: a.brand || '',
      model: a.model || '',
      serialNumber: a.serialNumber || '',
      purchasePrice: a.purchasePrice ?? 0,
      purchaseDate: a.purchaseDate ? a.purchaseDate.split('T')[0] : new Date().toISOString().split('T')[0],
      notes: a.notes || '',
      status: a.status || 'Available'
    };
    this.submitted = false;
    this.showForm = true;
  }

  save(formRef: any) {
    this.submitted = true;
    if (formRef.invalid) return;

    if (this.form.purchaseDate && this.form.purchaseDate > this.today) {
      this.showToast('error', 'Purchase date cannot be in the future.');
      return;
    }

    const sanitized: AssetForm = {
      name: this.form.name.trim(),
      assetCode: this.form.assetCode.trim(),
      category: this.form.category,
      brand: this.form.brand?.trim() || '',
      model: this.form.model?.trim() || '',
      serialNumber: this.form.serialNumber?.trim() || '',
      purchasePrice: this.form.purchasePrice ?? 0,
      purchaseDate: this.form.purchaseDate,
      notes: this.form.notes?.trim() || '',
      status: this.form.status,
    };

    if (this.editingAsset) {
      this.rest.request({ method: 'PUT', url: `/api/app/asset/${this.editingAsset.id}`, body: sanitized }).subscribe({
        next: () => { this.showForm = false; this.editingAsset = null; this.load(); this.showToast('success', 'Asset updated.'); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to update asset.'),
      });
    } else {
      this.rest.request({ method: 'POST', url: '/api/app/asset', body: sanitized }).subscribe({
        next: () => { this.showForm = false; this.load(); this.showToast('success', 'Asset added.'); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to save asset.'),
      });
    }
  }

  private emptyForm(): AssetForm {
    return {
      name: '', assetCode: '', category: 'Laptop', brand: '', model: '', serialNumber: '',
      purchasePrice: 0, purchaseDate: new Date().toISOString().split('T')[0], notes: '', status: 'Available',
    };
  }

  openAssign(a: any) {
    if (a.status !== 'Available') {
      this.showToast('error', 'This asset is already assigned. It must be returned before it can be reassigned.');
      return;
    }
    this.assignAsset = a;
    this.assignEmployeeId = '';
    this.assignNotes = '';
    this.loadEmployees();
  }

  private loadEmployees() {
    if (this.empLoaded) return;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/employee', params: { maxResultCount: 500, isCandidate: false } })
      .subscribe({ next: r => { this.employees = r.items || []; this.empLoaded = true; }, error: () => {} });
  }

  doAssign() {
    if (!this.assignEmployeeId) { this.showToast('error', 'Please select an employee.'); return; }
    this.rest.request({ method: 'POST', url: `/api/app/asset/${this.assignAsset.id}/assign`, body: { employeeId: this.assignEmployeeId, notes: this.assignNotes } })
      .subscribe({
        next: () => { this.assignAsset = null; this.assignEmployeeId = ''; this.assignNotes = ''; this.load(); this.showToast('success', 'Asset assigned.'); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to assign asset.'),
      });
  }

  returnAsset(id: string) {
    this.rest.request({ method: 'POST', url: `/api/app/asset/${id}/return`, body: {} }).subscribe({
      next: () => { this.load(); this.showToast('success', 'Asset returned.'); },
      error: () => this.showToast('error', 'Could not return asset.'),
    });
  }

  categoryIcon(c: string) {
    const map: any = { Laptop: 'fa-laptop', Mobile: 'fa-mobile-alt', Monitor: 'fa-desktop', Keyboard: 'fa-keyboard', Mouse: 'fa-mouse', Furniture: 'fa-chair', Vehicle: 'fa-car', Other: 'fa-box' };
    return map[c] || 'fa-box';
  }

  statusClass(s: string) {
    const map: any = {
      Available:   'bg-success-subtle text-success',
      Assigned:    'bg-primary-subtle text-primary',
      UnderRepair: 'bg-warning-subtle text-warning',
      Disposed:    'bg-danger-subtle text-danger',
    };
    return map[s] || 'bg-secondary-subtle text-secondary';
  }
}
