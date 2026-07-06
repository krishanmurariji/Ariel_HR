import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './departments.component.html',
})
export class DepartmentsComponent implements OnInit {

  departments: any[] = [];
  search = '';
  loading = false;
  saving = false;
  formError = '';

  // Toasts
  toasts: { id: number; type: 'success' | 'error'; message: string }[] = [];
  private _tid = 0;

  showModal = false;
  editId: string | null = null;
  form: any = this.emptyForm();

  // Confirm delete
  confirmDelete: any = null;
  deleting = false;

  constructor(private rest: RestService) {}

  ngOnInit() { this.load(); }

  load() {
    this.loading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/department', params: { maxResultCount: 200 } })
      .subscribe({
        next: r => { this.departments = r?.items || r || []; this.loading = false; },
        error: () => { this.loading = false; this.showToast('error', 'Failed to load departments.'); }
      });
  }

  // Getter — not method — so Angular template only recomputes when deps change
  get filteredDepartments(): any[] {
    if (!this.search) return this.departments;
    const q = this.search.toLowerCase();
    return this.departments.filter(d =>
      d.name?.toLowerCase().includes(q) || d.code?.toLowerCase().includes(q)
    );
  }

  emptyForm() {
    return { name: '', code: '', description: '', parentDepartmentId: null, displayOrder: 0 };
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

  save() {
    if (!this.form.name?.trim()) { this.formError = 'Department name is required.'; return; }
    this.formError = '';
    this.saving = true;
    const req = this.editId
      ? this.rest.request({ method: 'PUT', url: `/api/app/department/${this.editId}`, body: this.form })
      : this.rest.request({ method: 'POST', url: '/api/app/department', body: this.form });
    req.subscribe({
      next: () => {
        this.saving = false;
        this.showModal = false;
        this.showToast('success', this.editId ? 'Department updated.' : 'Department created.');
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
    this.rest.request({ method: 'DELETE', url: `/api/app/department/${d.id}` })
      .subscribe({
        next: () => { this.deleting = false; this.showToast('success', `"${d.name}" deleted.`); this.load(); },
        error: (err: any) => { this.deleting = false; this.showToast('error', err?.error?.error?.message || 'Delete failed.'); }
      });
  }

  deactivate(d: any) {
    this.rest.request({ method: 'POST', url: `/api/app/department/${d.id}/deactivate` })
      .subscribe({
        next: () => { this.showToast('success', `${d.name} deactivated.`); this.load(); },
        error: () => this.showToast('error', 'Could not deactivate department.')
      });
  }

  activate(d: any) {
    this.rest.request({ method: 'POST', url: `/api/app/department/${d.id}/activate` })
      .subscribe({
        next: () => { this.showToast('success', `${d.name} activated.`); this.load(); },
        error: () => this.showToast('error', 'Could not activate department.')
      });
  }

  showToast(type: 'success' | 'error', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
