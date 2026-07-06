import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

@Component({
  selector: 'app-timesheets',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './timesheets.component.html',
  styleUrl: './timesheets.component.scss',
})
export class TimesheetsComponent implements OnInit {
  entries: any[] = [];
  page = 0;
  pageSize = 10;
  get paged(): any[] {
    return this.entries.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }
  weekDays: any[] = [];
  weekTotal = 0;
  weekLabel = '';
  weekStart = new Date();
  fromDate = '';
  toDate = '';
  projectFilter = '';
  recentProjects: string[] = [];
  loading = false;
  saving = false;

  showForm = false;
  formError = '';
  form: any = this.defaultForm();

  // Toasts
  toasts: { id: number; type: 'success' | 'error' | 'warning'; message: string }[] = [];
  private _tid = 0;

  // Confirm delete
  confirmDelete: any = null;

  constructor(private rest: RestService) {
    this.setWeek(new Date());
  }

  ngOnInit() { this.load(); }

  defaultForm(): any {
    return {
      entryDate: this.localDateStr(new Date()),
      projectName: '',
      taskDescription: '',
      hoursLogged: 8,
      isBillable: true
    };
  }

  setWeek(date: Date) {
    const d = new Date(date);
    const day = d.getDay();
    const diff = d.getDate() - day + (day === 0 ? -6 : 1);
    this.weekStart = new Date(d.setDate(diff));
    const end = new Date(this.weekStart);
    end.setDate(end.getDate() + 6);
    this.fromDate = this.localDateStr(this.weekStart);
    this.toDate   = this.localDateStr(end);
    this.weekLabel = `${this.weekStart.toLocaleDateString('en-IN', { day: 'numeric', month: 'short' })} — ${end.toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' })}`;
  }

  prevWeek() { const d = new Date(this.weekStart); d.setDate(d.getDate() - 7); this.setWeek(d); this.load(); }
  nextWeek() { const d = new Date(this.weekStart); d.setDate(d.getDate() + 7); this.setWeek(d); this.load(); }

  load() {
    this.loading = true;
    this.page = 0;
    const params: any = { fromDate: this.fromDate, toDate: this.toDate, maxResultCount: 100 };
    if (this.projectFilter) params.projectName = this.projectFilter;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/timesheet', params })
      .subscribe({
        next: r => {
          this.entries = r.items || [];
          this.buildWeekBars();
          this.weekTotal = this.entries.reduce((s: number, e: any) => s + (e.hoursLogged || 0), 0);
          this.recentProjects = [...new Set(this.entries.map((e: any) => e.projectName))].slice(0, 10) as string[];
          this.loading = false;
        },
        error: () => { this.loading = false; this.showToast('error', 'Failed to load timesheets.'); }
      });
  }

  buildWeekBars() {
    const days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
    this.weekDays = days.map((label, i) => {
      const date = new Date(this.weekStart);
      date.setDate(date.getDate() + i);
      const dateStr = this.localDateStr(date); // use local date string, not ISO (avoids timezone drift)
      const hours = this.entries
        .filter(e => e.entryDate?.startsWith(dateStr))
        .reduce((s: number, e: any) => s + (e.hoursLogged || 0), 0);
      return { label, hours, dateStr };
    });
  }

  openForm() {
    this.form = this.defaultForm();
    this.formError = '';
    this.showForm = true;
  }

  save() {
    if (!this.form.projectName?.trim())     { this.formError = 'Project name is required.'; return; }
    if (!this.form.taskDescription?.trim()) { this.formError = 'Task description is required.'; return; }
    if (!this.form.hoursLogged || this.form.hoursLogged <= 0 || this.form.hoursLogged > 24) {
      this.formError = 'Hours logged must be between 0.1 and 24.'; return;
    }
    if (!this.form.entryDate) { this.formError = 'Entry date is required.'; return; }
    this.formError = '';
    this.saving = true;
    this.rest.request({ method: 'POST', url: '/api/app/timesheet', body: this.form })
      .subscribe({
        next: () => { this.saving = false; this.showForm = false; this.showToast('success', 'Timesheet entry saved.'); this.load(); },
        error: (err: any) => { this.saving = false; this.formError = err?.error?.error?.message || 'Failed to save entry.'; }
      });
  }

  submit(id: string) {
    this.rest.request({ method: 'POST', url: `/api/app/timesheet/${id}/submit`, body: {} })
      .subscribe({
        next: () => { this.showToast('success', 'Entry submitted for approval.'); this.load(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Submit failed.')
      });
  }

  askDelete(entry: any) { this.confirmDelete = entry; }

  doDelete() {
    if (!this.confirmDelete) return;
    const entry = this.confirmDelete;
    this.confirmDelete = null;
    this.rest.request({ method: 'DELETE', url: `/api/app/timesheet/${entry.id}` })
      .subscribe({
        next: () => { this.showToast('success', 'Entry deleted.'); this.load(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Delete failed.')
      });
  }

  statusClass(s: string) {
    return {
      'bg-secondary-subtle text-secondary': s === 'Draft',
      'bg-primary-subtle text-primary':     s === 'Submitted',
      'bg-success-subtle text-success':     s === 'Approved',
      'bg-danger-subtle text-danger':       s === 'Rejected'
    };
  }

  // Use local date string to avoid UTC timezone drift in week bar matching
  private localDateStr(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`;
  }

  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
