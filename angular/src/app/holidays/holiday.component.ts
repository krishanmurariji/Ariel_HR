import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

// ── Predefined Indian holiday data by state ───────────────────────────────────
interface PredefinedHoliday {
  name: string;
  date: string; // MM-DD
  type: string;
}

interface StateHolidays {
  state: string;
  holidays: PredefinedHoliday[];
}

const NATIONAL_HOLIDAYS: PredefinedHoliday[] = [
  { name: 'Republic Day', date: '01-26', type: 'National' },
  { name: 'Holi', date: '03-14', type: 'National' },
  { name: 'Good Friday', date: '04-18', type: 'National' },
  { name: 'Ram Navami', date: '04-06', type: 'National' },
  { name: 'Ambedkar Jayanti', date: '04-14', type: 'National' },
  { name: 'Maharashtra Day / May Day', date: '05-01', type: 'National' },
  { name: 'Eid ul-Fitr', date: '04-10', type: 'National' },
  { name: 'Eid ul-Adha', date: '06-17', type: 'National' },
  { name: 'Independence Day', date: '08-15', type: 'National' },
  { name: 'Janmashtami', date: '08-16', type: 'National' },
  { name: 'Ganesh Chaturthi', date: '08-27', type: 'National' },
  { name: 'Gandhi Jayanti', date: '10-02', type: 'National' },
  { name: 'Dussehra', date: '10-02', type: 'National' },
  { name: 'Diwali', date: '10-20', type: 'National' },
  { name: 'Diwali (Laxmi Puja)', date: '10-21', type: 'National' },
  { name: 'Bhai Dooj', date: '10-23', type: 'National' },
  { name: 'Guru Nanak Jayanti', date: '11-15', type: 'National' },
  { name: 'Christmas', date: '12-25', type: 'National' },
];

const STATE_HOLIDAYS: StateHolidays[] = [
  {
    state: 'Maharashtra',
    holidays: [
      { name: 'Maharashtra Day', date: '05-01', type: 'Regional' },
      { name: 'Gudi Padwa', date: '03-30', type: 'Regional' },
      { name: 'Chhatrapati Shivaji Maharaj Jayanti', date: '02-19', type: 'Regional' },
    ],
  },
  {
    state: 'Karnataka',
    holidays: [
      { name: 'Karnataka Rajyotsava', date: '11-01', type: 'Regional' },
      { name: 'Ugadi', date: '03-30', type: 'Regional' },
      { name: 'Mysuru Dasara', date: '10-02', type: 'Regional' },
      { name: 'Basava Jayanti', date: '05-10', type: 'Regional' },
    ],
  },
  {
    state: 'Tamil Nadu',
    holidays: [
      { name: 'Pongal', date: '01-14', type: 'Regional' },
      { name: 'Tamil New Year (Puthandu)', date: '04-14', type: 'Regional' },
      { name: 'Tamil Nadu Day', date: '11-01', type: 'Regional' },
    ],
  },
  {
    state: 'Gujarat',
    holidays: [
      { name: 'Gujarat Day', date: '05-01', type: 'Regional' },
      { name: 'Uttarayan (Makar Sankranti)', date: '01-14', type: 'Regional' },
      { name: 'Navratri (Last Day)', date: '10-11', type: 'Regional' },
    ],
  },
  {
    state: 'Delhi / NCR',
    holidays: [
      { name: 'Delhi Foundation Day', date: '12-12', type: 'Regional' },
      { name: 'Lohri', date: '01-13', type: 'Regional' },
      { name: 'Baisakhi', date: '04-13', type: 'Regional' },
    ],
  },
  {
    state: 'Rajasthan',
    holidays: [
      { name: 'Rajasthan Day', date: '03-30', type: 'Regional' },
      { name: 'Gangaur', date: '04-05', type: 'Regional' },
    ],
  },
  {
    state: 'West Bengal',
    holidays: [
      { name: 'Durga Puja Mahashtami', date: '10-01', type: 'Regional' },
      { name: 'Durga Puja Navami', date: '10-02', type: 'Regional' },
      { name: 'Durga Puja Dashami', date: '10-03', type: 'Regional' },
      { name: 'Kali Puja', date: '11-01', type: 'Regional' },
    ],
  },
  {
    state: 'Telangana / Andhra Pradesh',
    holidays: [
      { name: 'Telangana Formation Day', date: '06-02', type: 'Regional' },
      { name: 'Ugadi', date: '03-30', type: 'Regional' },
      { name: 'Sri Rama Navami', date: '04-06', type: 'Regional' },
    ],
  },
  {
    state: 'Kerala',
    holidays: [
      { name: 'Kerala Piravi', date: '11-01', type: 'Regional' },
      { name: 'Onam / Thiruvonam', date: '09-05', type: 'Regional' },
      { name: 'Vishu', date: '04-14', type: 'Regional' },
    ],
  },
  {
    state: 'Punjab / Haryana',
    holidays: [
      { name: 'Lohri', date: '01-13', type: 'Regional' },
      { name: 'Baisakhi', date: '04-13', type: 'Regional' },
      { name: 'Haryana Heroes\' Memorial Day', date: '09-23', type: 'Regional' },
    ],
  },
];

interface HolidayRow {
  id?: string;
  name: string;
  date: string;
  type: string;
  description?: string;
  isOptional: boolean;
  isActive?: boolean;
  isEditing?: boolean;
  isNew?: boolean;
  selected?: boolean;
}

@Component({
  selector: 'app-holiday',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './holiday.component.html',
})
export class HolidayComponent implements OnInit {
  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  // ── Grid data ──────────────────────────────────────────────────────────────
  holidays: HolidayRow[] = [];
  totalCount = 0;
  page = 0;
  pageSize = 10;  searchText = '';
  filterType = '';
  filterActive: '' | 'true' | 'false' = '';
  currentYear = new Date().getFullYear();

  // ── Bulk-create wizard ─────────────────────────────────────────────────────
  showWizard = false;
  wizardYear = this.currentYear;
  expandedState: string | null = null;
  selectedPredefined: Set<string> = new Set(); // key: `${state}|${name}|${date}`
  customRows: HolidayRow[] = [];
  nationalSelected: Set<string> = new Set(); // key: `${name}|${date}`

  readonly NATIONAL_HOLIDAYS = NATIONAL_HOLIDAYS;
  readonly STATE_HOLIDAYS = STATE_HOLIDAYS;

  loading = false;

  // ── Toast ──────────────────────────────────────────────────────────────────
  toasts: { id: number; type: string; message: string }[] = [];
  private _toastId = 0;

  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._toastId;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }

  // ── Confirm Delete ─────────────────────────────────────────────────────────
  confirmDelete: HolidayRow | null = null;
  askDelete(h: HolidayRow) { this.confirmDelete = h; }
  doDelete() {
    if (!this.confirmDelete) return;
    const h = this.confirmDelete;
    this.confirmDelete = null;
    this.rest.request({ method: 'DELETE', url: `/api/app/holiday/${h.id}` })
      .subscribe({
        next: () => { this.showToast('success', `"${h.name}" deleted.`); this.page = 0; this.loadHolidays(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Delete failed.')
      });
  }

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.Holidays.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.Holidays.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.Holidays.Delete');
    this.loadHolidays();
  }

  // ── Queries ────────────────────────────────────────────────────────────────

  loadHolidays() {
    this.loading = true;
    const params: any = {
      year: this.currentYear,
      skipCount: 0,
      maxResultCount: 500,
    };
    if (this.searchText) params.search = this.searchText;
    if (this.filterType) params.type = this.filterType;
    if (this.filterActive !== '') params.isActive = this.filterActive;

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/holiday', params })
      .subscribe({
        next: r => {
          this.holidays = (r.items || []).map((h: any) => ({ ...h, isEditing: false }));
          this.totalCount = r.totalCount ?? r.items?.length ?? 0;
          this.loading = false;
        },
        error: () => { this.loading = false; }
      });
  }

  // ── Inline edit ────────────────────────────────────────────────────────────

  startEdit(h: HolidayRow) { h.isEditing = true; }

  cancelEdit(h: HolidayRow) {
    if (h.isNew) {
      this.holidays = this.holidays.filter(x => x !== h);
    } else {
      h.isEditing = false;
      this.loadHolidays(); // refresh to discard in-memory changes
    }
  }

  saveEdit(h: HolidayRow) {
    if (!h.name?.trim()) { this.showToast('warning', 'Holiday name is required.'); return; }
    if (!h.date) { this.showToast('warning', 'Date is required.'); return; }
    if ((h as any).__saving) return; // duplicate-click guard
    (h as any).__saving = true;
    const body = { name: h.name.trim(), date: h.date, type: h.type || 'National', description: h.description, isOptional: h.isOptional };
    const req = h.id
      ? this.rest.request({ method: 'PUT', url: `/api/app/holiday/${h.id}`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/holiday', body });
    req.subscribe({
      next: () => { (h as any).__saving = false; h.isEditing = false; this.showToast('success', `"${h.name}" saved.`); this.page = 0; this.loadHolidays(); },
      error: (err: any) => { (h as any).__saving = false; this.showToast('error', err?.error?.error?.message || 'Save failed.'); }
    });
  }

  toggleActive(h: HolidayRow) {
    if (!this.canEdit) return;
    this.rest.request({
      method: 'PUT',
      url: `/api/app/holiday/${h.id}/is-active`,
      body: { isActive: !h.isActive }
    }).subscribe({
      next: () => { this.showToast('success', `Holiday ${h.isActive ? 'deactivated' : 'activated'}.`); this.loadHolidays(); },
      error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Update failed.')
    });
  }

  deleteHoliday(h: HolidayRow) { this.askDelete(h); }

  // ── Bulk-create wizard ─────────────────────────────────────────────────────

  openWizard() {
    this.showWizard = true;
    this.selectedPredefined.clear();
    this.nationalSelected.clear();
    this.customRows = [];
    this.expandedState = null;
  }

  closeWizard() { this.showWizard = false; }

  // Select all National Holidays
  selectAllNational() {
    this.NATIONAL_HOLIDAYS.forEach(h => {
      this.nationalSelected.add(`${h.name}|${h.date}`);
    });
  }

  // Clear all National Holidays
  deselectAllNational() {
    this.nationalSelected.clear();
  }

  toggleNational(h: PredefinedHoliday) {
    const key = `${h.name}|${h.date}`;
    this.nationalSelected.has(key) ? this.nationalSelected.delete(key) : this.nationalSelected.add(key);
  }

  isNationalSelected(h: PredefinedHoliday) { return this.nationalSelected.has(`${h.name}|${h.date}`); }

  toggleExpand(state: string) {
    this.expandedState = this.expandedState === state ? null : state;
  }

  toggleStateHoliday(state: string, h: PredefinedHoliday) {
    const key = `${state}|${h.name}|${h.date}`;
    this.selectedPredefined.has(key) ? this.selectedPredefined.delete(key) : this.selectedPredefined.add(key);
  }

  isStateHolidaySelected(state: string, h: PredefinedHoliday) {
    return this.selectedPredefined.has(`${state}|${h.name}|${h.date}`);
  }

  // Select all Regional Holidays for a specific state
  selectAllState(sh: StateHolidays) {
    sh.holidays.forEach(h => this.selectedPredefined.add(`${sh.state}|${h.name}|${h.date}`));
  }

  // Clear all Regional Holidays for a specific state
  deselectAllState(sh: StateHolidays) {
    sh.holidays.forEach(h => this.selectedPredefined.delete(`${sh.state}|${h.name}|${h.date}`));
  }

  addCustomRow() {
    this.customRows.push({ name: '', date: '', type: 'Optional', isOptional: true, isNew: true });
  }

  removeCustomRow(i: number) { this.customRows.splice(i, 1); }

  get selectedCount(): number {
    return this.nationalSelected.size + this.selectedPredefined.size + this.customRows.filter(r => r.name && r.date).length;
  }

  submitBulk() {
    const year = this.wizardYear;
    const items: any[] = [];

    // National
    NATIONAL_HOLIDAYS.forEach(h => {
      if (this.nationalSelected.has(`${h.name}|${h.date}`)) {
        items.push({ name: h.name, date: `${year}-${h.date}`, type: h.type, isOptional: false });
      }
    });

    // State-specific
    STATE_HOLIDAYS.forEach(sh => {
      sh.holidays.forEach(h => {
        if (this.selectedPredefined.has(`${sh.state}|${h.name}|${h.date}`)) {
          items.push({ name: h.name, date: `${year}-${h.date}`, type: h.type, description: sh.state, isOptional: false });
        }
      });
    });

    // Custom
    this.customRows.forEach(r => {
      if (r.name && r.date) {
        items.push({ name: r.name, date: r.date, type: r.type || 'Optional', description: r.description, isOptional: r.isOptional });
      }
    });

    if (!items.length) { this.showToast('warning', 'Select at least one holiday to import.'); return; }

    this.loading = true;
    this.rest.request({ method: 'POST', url: '/api/app/holiday/bulk-create', body: { holidays: items } })
      .subscribe({
        next: () => { this.loading = false; this.showWizard = false; this.showToast('success', `${items.length} holiday(s) imported successfully.`); this.page = 0; this.loadHolidays(); },
        error: (err: any) => { this.loading = false; this.showToast('error', err?.error?.error?.message || 'Import failed.'); }
      });
  }

  countStateSelected(state: string, holidays: PredefinedHoliday[]): number {
    return holidays.filter(h => this.selectedPredefined.has(`${state}|${h.name}|${h.date}`)).length;
  }

  typeOptions = ['National', 'Regional', 'Optional', 'Company'];

  typeClass(type: string | undefined): string {
    switch ((type || 'National').toLowerCase()) {
      case 'national': return 'bg-primary-subtle text-primary';
      case 'regional': return 'bg-success-subtle text-success';
      case 'optional': return 'bg-secondary-subtle text-secondary';
      case 'company':  return 'bg-warning-subtle text-warning';
      default: return 'bg-secondary-subtle text-secondary';
    }
  }

  get paged(): HolidayRow[] {
    return this.holidays.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }
}