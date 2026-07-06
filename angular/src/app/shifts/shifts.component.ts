import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

export interface ShiftDto {
  id: string;
  name: string;
  code: string;
  startTime: string;
  endTime: string;
  workingHours: number;
  gracePeriodMinutes: number;
  isFlexible: boolean;
  workingDays: string;
  isActive: boolean;
}

export interface ShiftForm {
  name: string;
  code: string;
  startTime: string;
  endTime: string;
  gracePeriodMinutes: number;
  isFlexible: boolean;
  workingDays: string;
}

@Component({
  selector: 'app-shifts',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './shifts.component.html',
})
export class ShiftsComponent implements OnInit {

  // ── Data ────────────────────────────────────────────────────────────────────
  shifts: ShiftDto[] = [];
  loading = false;

  // ── Permissions ─────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  // ── Global search ────────────────────────────────────────────────────────────
  globalSearch = '';

  // ── Advanced filter panel ────────────────────────────────────────────────────
  showFilters = false;
  filters = { name: '', code: '', status: '', type: '' };
  activeFilters = { name: '', code: '', status: '', type: '' };
  get hasActiveFilters(): boolean {
    return !!(this.activeFilters.name || this.activeFilters.code ||
              this.activeFilters.status || this.activeFilters.type);
  }

  // ── Pagination ──────────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;

  get paged(): ShiftDto[] {
    return this.filtered.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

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

  // ── Modal ────────────────────────────────────────────────────────────────────
  showModal  = false;
  editingId: string | null = null;
  submitted  = false;
  timeError  = '';

  form: ShiftForm = this.emptyForm();

  // ── Day labels (Mon=1 … Sun=7) ────────────────────────────────────────────
  readonly DAY_LABELS = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'];
  readonly DAY_FULL   = ['Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday'];
  selectedDays: boolean[] = [true, true, true, true, true, false, false];

  constructor(
    private rest: RestService,
    private permission: PermissionService,
  ) {}

  ngOnInit(): void {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.Shifts.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.Shifts.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.Shifts.Delete');
    this.load();
  }

  // ── API calls ────────────────────────────────────────────────────────────────
  load(): void {
    this.loading = true;
    this.rest.request<void, { items: ShiftDto[] }>({
      method: 'GET',
      url: '/api/app/shift',
      params: { maxResultCount: 200, skipCount: 0 },
    }).subscribe({
      next: res => { this.shifts = res?.items || []; this.loading = false; },
      error: ()  => { this.loading = false; },
    });
  }

  // ── Filtering ────────────────────────────────────────────────────────────────
  get filtered(): ShiftDto[] {
    const g = this.globalSearch.toLowerCase().trim();
    const f = this.activeFilters;
    return this.shifts.filter(s => {
      // global
      if (g && !s.name.toLowerCase().includes(g) && !s.code.toLowerCase().includes(g)) return false;
      // advanced
      if (f.name   && !s.name.toLowerCase().includes(f.name.toLowerCase()))   return false;
      if (f.code   && !s.code.toLowerCase().includes(f.code.toLowerCase()))   return false;
      if (f.status === 'active'   && !s.isActive)  return false;
      if (f.status === 'inactive' &&  s.isActive)  return false;
      if (f.type   === 'flexible' && !s.isFlexible) return false;
      if (f.type   === 'fixed'    &&  s.isFlexible) return false;
      return true;
    });
  }

  applyFilters(): void {
    this.activeFilters = { ...this.filters };
    this.showFilters = false;
    this.page = 0;
  }

  clearFilters(): void {
    this.filters       = { name: '', code: '', status: '', type: '' };
    this.activeFilters = { name: '', code: '', status: '', type: '' };
    this.page = 0;
  }

  onSearchChange(): void {
    this.page = 0;
  }

  // ── Working days helpers ─────────────────────────────────────────────────────
  parseDays(json: string): boolean[] {
    try {
      const arr: number[] = JSON.parse(json || '[1,2,3,4,5]');
      return [1,2,3,4,5,6,7].map(d => arr.includes(d));
    } catch {
      return [true, true, true, true, true, false, false];
    }
  }

  dayBadges(json: string): string[] {
    return this.parseDays(json)
      .map((on, i) => on ? this.DAY_LABELS[i] : null)
      .filter((d): d is string => d !== null);
  }

  toggleDay(i: number): void {
    this.selectedDays[i] = !this.selectedDays[i];
  }

  get workingDaysJson(): string {
    return JSON.stringify([1,2,3,4,5,6,7].filter((_, i) => this.selectedDays[i]));
  }

  // ── Working hours display ────────────────────────────────────────────────────
  // Handles overnight/cross-midnight shifts (e.g. 21:00 → 06:00 = 9 h).
  calcHours(start: string, end: string): string {
    if (!start || !end) return '-';
    const [sh, sm] = start.split(':').map(Number);
    const [eh, em] = end.split(':').map(Number);
    let mins = (eh * 60 + em) - (sh * 60 + sm);
    if (mins < 0) mins += 24 * 60;   // crosses midnight
    if (mins === 0) return '-';       // identical times = invalid
    return (mins / 60).toFixed(1) + 'h';
  }

  // ── Modal ────────────────────────────────────────────────────────────────────
  openCreate(): void {
    this.editingId    = null;
    this.form         = this.emptyForm();
    this.selectedDays = [true, true, true, true, true, false, false];
    this.submitted    = false;
    this.timeError    = '';
    this.showModal    = true;
  }

  openEdit(s: ShiftDto): void {
    this.editingId    = s.id;
    this.form         = {
      name:               s.name,
      code:               s.code,
      startTime:          s.startTime,
      endTime:            s.endTime,
      gracePeriodMinutes: s.gracePeriodMinutes,
      isFlexible:         s.isFlexible,
      workingDays:        s.workingDays,
    };
    this.selectedDays = this.parseDays(s.workingDays);
    this.submitted    = false;
    this.timeError    = '';
    this.showModal    = true;
  }

  closeModal(): void {
    this.showModal = false;
  }

  save(formRef: any): void {
    this.submitted = true;
    this.timeError = '';

    if (formRef.invalid) return;

    // Reject only if start and end are exactly the same (zero-duration shift).
    // End < start is valid — it means the shift crosses midnight (night shift).
    if (this.form.startTime && this.form.endTime &&
        this.form.startTime === this.form.endTime) {
      this.timeError = 'Start time and end time cannot be the same.';
      return;
    }

    // Validate at least one working day
    if (!this.selectedDays.some(Boolean)) {
      this.timeError = 'Please select at least one working day.';
      return;
    }

    const body = { ...this.form, workingDays: this.workingDaysJson };
    const isEdit = !!this.editingId;
    const url    = isEdit ? `/api/app/shift/${this.editingId}` : '/api/app/shift';

    this.rest.request({ method: isEdit ? 'PUT' : 'POST', url, body })
      .subscribe({
        next: () => { this.closeModal(); this.load(); this.showToast('success', isEdit ? 'Shift updated.' : 'Shift created.'); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to save shift.'),
      });
  }

  deactivate(s: ShiftDto): void {
    this.rest.request({ method: 'POST', url: `/api/app/shift/${s.id}/deactivate` })
      .subscribe({
        next: () => { this.load(); this.showToast('success', `${s.name} deactivated.`); },
        error: () => this.showToast('error', 'Could not deactivate shift.'),
      });
  }

  activate(s: ShiftDto): void {
    this.rest.request({ method: 'POST', url: `/api/app/shift/${s.id}/activate` })
      .subscribe({
        next: () => { this.load(); this.showToast('success', `${s.name} activated.`); },
        error: () => this.showToast('error', 'Could not activate shift.'),
      });
  }

  // ── Helpers ──────────────────────────────────────────────────────────────────
  private emptyForm(): ShiftForm {
    return { name: '', code: '', startTime: '09:00', endTime: '18:00',
             gracePeriodMinutes: 15, isFlexible: false, workingDays: '[1,2,3,4,5]' };
  }

  trackById(_: number, s: ShiftDto): string { return s.id; }
}
