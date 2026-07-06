import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';

@Component({
  selector: 'app-designations',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './designations.component.html',
})
export class DesignationsComponent implements OnInit {

  designations: any[] = [];
  departments: any[] = [];
  search = '';
  status = 'all';
  loading = false;
  saving = false;
  formError = '';

  showModal = false;
  showDetails = false;
  editId: string | null = null;
  selected: any = null;

  form: any = this.emptyForm();

  // Confirm delete
  confirmDelete: any = null;
  deleting = false;

  // Toasts
  toasts: { id: number; type: 'success' | 'error'; message: string }[] = [];
  private _tid = 0;

  constructor(private rest: RestService) {}

  ngOnInit() { this.load(); this.loadDepartments(); }

  get filtered(): any[] {
    return this.designations.filter(d =>
      (!this.search ||
        d.name?.toLowerCase().includes(this.search.toLowerCase()) ||
        d.code?.toLowerCase().includes(this.search.toLowerCase())) &&
      (this.status === 'all' ||
        (this.status === 'active' && d.isActive) ||
        (this.status === 'inactive' && !d.isActive))
    );
  }

  load() {
    this.loading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/designation', params: { maxResultCount: 200 } })
      .subscribe({
        next: res => { this.designations = res?.items || res || []; this.loading = false; },
        error: () => { this.loading = false; this.showToast('error', 'Failed to load designations.'); }
      });
  }

  loadDepartments() {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/department/lookup' })
      .subscribe({
        next: res => this.departments = res || [],
        error: () => {}
      });
  }

  emptyForm() {
    return { name: '', code: '', level: 1, description: '', departmentId: null };
  }

  openCreate() {
    this.editId = null;
    this.form = this.emptyForm();
    this.formError = '';
    this.showModal = true;
  }

  openEdit(d: any) {
    this.editId = d.id;
    this.form = { ...d };
    this.formError = '';
    this.showModal = true;
  }

  closeModal() { this.showModal = false; }

  viewDetails(d: any) { this.selected = d; this.showDetails = true; }

  save() {
    if (!this.form.name?.trim()) { this.formError = 'Designation name is required.'; return; }
    if (!this.form.level || this.form.level < 1) { this.formError = 'Level must be at least 1.'; return; }
    this.formError = '';
    this.saving = true;
    const req = this.editId
      ? this.rest.request({ method: 'PUT', url: `/api/app/designation/${this.editId}`, body: this.form })
      : this.rest.request({ method: 'POST', url: '/api/app/designation', body: this.form });
    req.subscribe({
      next: () => {
        this.saving = false;
        this.showModal = false;
        this.showToast('success', this.editId ? 'Designation updated.' : 'Designation created.');
        this.load();
      },
      error: (err: any) => {
        this.saving = false;
        this.formError = err?.error?.error?.message || 'Failed to save. Please try again.';
      }
    });
  }

  askDelete(d: any) { this.confirmDelete = d; }

  doDelete() {
    if (!this.confirmDelete) return;
    const d = this.confirmDelete;
    this.confirmDelete = null;
    this.deleting = true;
    this.rest.request({ method: 'DELETE', url: `/api/app/designation/${d.id}` })
      .subscribe({
        next: () => { this.deleting = false; this.showToast('success', `"${d.name}" deleted.`); this.load(); },
        error: (err: any) => { this.deleting = false; this.showToast('error', err?.error?.error?.message || 'Delete failed.'); }
      });
  }

  deactivate(d: any) {
    this.rest.request({ method: 'POST', url: `/api/app/designation/${d.id}/deactivate` })
      .subscribe({
        next: () => { this.showToast('success', `${d.name} deactivated.`); this.load(); },
        error: () => this.showToast('error', 'Could not deactivate designation.')
      });
  }

  activate(d: any) {
    this.rest.request({ method: 'POST', url: `/api/app/designation/${d.id}/activate` })
      .subscribe({
        next: () => { this.showToast('success', `${d.name} activated.`); this.load(); },
        error: () => this.showToast('error', 'Could not activate designation.')
      });
  }

  showToast(type: 'success' | 'error', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
