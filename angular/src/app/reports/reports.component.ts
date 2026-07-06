import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { RestService } from '@abp/ng.core';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './reports.component.html',
  // styleUrl: './reports.component.scss',
})
export class ReportsComponent implements OnInit, OnDestroy {

  // ── Navigation ────────────────────────────────────────────────────────────

  activeCategory = 'attendance';
  activeReport   = 'attendance-summary';

  categories = [
    { key: 'attendance', label: 'Attendance',  icon: 'fa-calendar-check',
      subReports: [
        { key: 'attendance-summary', label: 'Monthly Summary'    },
        { key: 'late-arrivals',      label: 'Late Arrivals'      },
        { key: 'early-exits',        label: 'Early Exits'        },
        { key: 'overtime',           label: 'Overtime'           },
        { key: 'regularization',     label: 'Regularization'     },
        { key: 'absenteeism-trend',  label: 'Absenteeism Trend'  },
      ]},
    { key: 'leaves', label: 'Leaves', icon: 'fa-umbrella-beach',
      subReports: [
        { key: 'leave-summary',  label: 'Leave Summary'       },
        { key: 'leave-balance',  label: 'Leave Balance'       },
        { key: 'pending-leaves', label: 'Pending Approvals'   },
        { key: 'leave-trend',    label: 'Leave Trend'         },
        { key: 'lop-report',     label: 'LOP Report'          },
      ]},
    { key: 'payroll', label: 'Payroll', icon: 'fa-rupee-sign',
      subReports: [{ key: 'payroll', label: 'Payroll Summary' }] },
  ];

  get currentCategory() { return this.categories.find(c => c.key === this.activeCategory); }

  get currentSubReports() { return this.currentCategory?.subReports ?? []; }

  // ── Filters ───────────────────────────────────────────────────────────────

  selectedMonth = new Date().getMonth() + 1;
  selectedYear  = new Date().getFullYear();

  months = [
    { v: 1, l: 'January' }, { v: 2, l: 'February' }, { v: 3, l: 'March' },
    { v: 4, l: 'April' },   { v: 5, l: 'May' },       { v: 6, l: 'June' },
    { v: 7, l: 'July' },    { v: 8, l: 'August' },    { v: 9, l: 'September' },
    { v: 10, l: 'October' },{ v: 11, l: 'November' }, { v: 12, l: 'December' },
  ];
  years = [2023, 2024, 2025, 2026];

  get monthLabel(): string { return this.months.find(m => m.v === this.selectedMonth)?.l ?? ''; }

  // ── Data & state ──────────────────────────────────────────────────────────

  loading    = false;
  reportData: any = null;
  errorMessage: string | null = null;

  // ── Pagination ────────────────────────────────────────────────────────────

  page     = 0;
  pageSize = 10;
  /** Reports where the result IS the row array (not wrapped in .rows) */
  private readonly ARRAY_REPORTS = new Set([
    'pending-leaves', 'lop-report'
  ]);

  /** Reports that don't need employee-row pagination */
  private readonly NO_PAGINATION = new Set([
    'leave-trend', 'absenteeism-trend'
  ]);

  get allRows(): any[] {
    if (!this.reportData) return [];
    if (this.ARRAY_REPORTS.has(this.activeReport)) {
      return Array.isArray(this.reportData) ? this.reportData : [];
    }
    const rows = this.reportData.rows ?? [];

    // Leave Balance: backend returns one row per employee with a nested `balances[]`
    // (one entry per leave type) — flatten to one row per employee+leaveType.
    if (this.activeReport === 'leave-balance') {
      return rows.flatMap((r: any) => (r.balances ?? []).map((b: any) => ({
        employeeName: r.employeeName, employeeCode: r.employeeCode, department: r.department,
        leaveType: b.leaveType, allocated: b.allocated, taken: b.taken, pending: b.pending, available: b.available
      })));
    }

    // Leave Summary: backend returns one row per employee with a `leavesByType` dict —
    // flatten to one row per employee+leaveType (skip types with 0 days taken).
    if (this.activeReport === 'leave-summary') {
      return rows.flatMap((r: any) =>
        Object.entries(r.leavesByType ?? {})
          .filter(([, days]) => (days as number) > 0)
          .map(([leaveType, days]) => ({
            employeeName: r.employeeName, employeeCode: r.employeeCode, department: r.department,
            leaveType, daysTaken: days, total: r.total
          }))
      );
    }

    return rows;
  }

  get totalRows(): number { return this.allRows.length; }

  get pagedRows(): any[] {
    if (this.NO_PAGINATION.has(this.activeReport)) return this.allRows;
    return this.allRows.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  get showPagination(): boolean {
    return !this.NO_PAGINATION.has(this.activeReport) && this.totalRows > this.pageSize;
  }

  get pages(): number[] {
    const total = Math.ceil(this.totalRows / this.pageSize);
    if (total <= 7) return Array.from({ length: total }, (_, i) => i);
    // Smart window: always show first, last, current ±2
    const set = new Set<number>([0, total - 1]);
    for (let i = Math.max(0, this.page - 2); i <= Math.min(total - 1, this.page + 2); i++) set.add(i);
    return [...set].sort((a, b) => a - b);
  }

  goPage(p: number) { this.page = p; }
  min(a: number, b: number) { return Math.min(a, b); }
  sumArray(arr: number[]): number { return arr?.reduce((a, b) => a + b, 0) ?? 0; }

  // ── URL map ───────────────────────────────────────────────────────────────

  private urlFor(): { url: string; params?: any } | null {
    const m = this.selectedMonth, y = this.selectedYear;
    const map: Record<string, { url: string; params?: any }> = {
      'payroll':            { url: '/api/app/report/payroll-report',        params: { month: m, year: y } },
      'attendance-summary': { url: '/api/app/report/attendance-summary',    params: { month: m, year: y } },
      'late-arrivals':      { url: '/api/app/report/late-arrivals',         params: { month: m, year: y } },
      'early-exits':        { url: '/api/app/report/early-exits',           params: { month: m, year: y } },
      'overtime':           { url: '/api/app/report/overtime',              params: { month: m, year: y } },
      'regularization':     { url: '/api/app/report/regularization-report', params: { month: m, year: y } },
      'absenteeism-trend':  { url: '/api/app/report/absenteeism-trend',     params: { year: y } },
      'leave-summary':      { url: '/api/app/report/leave-summary',         params: { month: m, year: y } },
      'leave-balance':      { url: '/api/app/report/leave-balance-report',  params: { year: y } },
      'pending-leaves':     { url: '/api/app/report/pending-leave-approvals' },
      'leave-trend':        { url: '/api/app/report/leave-trend',           params: { year: y } },
      'lop-report':         { url: '/api/app/report/lop-report',            params: { month: m, year: y } },
    };
    return map[this.activeReport] ?? null;
  }

  // ── Filter visibility ─────────────────────────────────────────────────────

  get showMonthFilter(): boolean {
    return !['absenteeism-trend','leave-balance','leave-trend','pending-leaves','lop-report']
      .includes(this.activeReport);
  }

  get showYearFilter(): boolean {
    return !['pending-leaves'].includes(this.activeReport);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────

  private routeSub?: Subscription;

  constructor(private rest: RestService, private route: ActivatedRoute) {}

  ngOnInit() {
    this.routeSub = this.route.data.subscribe(data => {
      this.activeCategory = data['category'] ?? 'attendance';
      this.activeReport   = data['report']   ?? 'attendance-summary';
      this.loadReport();
    });
  }

  ngOnDestroy() {
    this.routeSub?.unsubscribe();
  }

  selectReport(key: string) {
    this.activeReport = key;
    this.loadReport();
  }

  loadReport() {
    this.page = 0;
    this.reportData = null;
    this.errorMessage = null;
    const cfg = this.urlFor();
    if (!cfg) return;
    this.loading = true;
    this.rest.request<any, any>({ method: 'GET', url: cfg.url, params: cfg.params })
      .subscribe({
        next: r  => { this.reportData = r; this.loading = false; },
        error: (err: any) => {
          this.loading = false;
          this.errorMessage = err?.status === 403
            ? "You don't have permission to view this report."
            : (err?.error?.error?.message || 'Something went wrong loading this report.');
        }
      });
  }

  onFilterChange() {
    // Reset page to 0 whenever filters change (already done in loadReport, belt-and-suspenders)
    this.page = 0;
    this.loadReport();
  }

  // ── Computed stat-card figures (derived client-side from the row data actually returned) ──

  private avg(nums: number[]): number {
    return nums.length ? nums.reduce((a, b) => a + b, 0) / nums.length : 0;
  }

  /** Attendance Summary: average WFH days per employee, from the rows already loaded. */
  get avgWfhDays(): number {
    const rows: any[] = this.reportData?.rows ?? [];
    return this.avg(rows.map(r => r.wfh ?? 0));
  }

  /** Attendance Summary: average total worked hours per employee. */
  get avgWorkedHoursAcrossEmployees(): number {
    const rows: any[] = this.reportData?.rows ?? [];
    return this.avg(rows.map(r => r.totalWorkedHours ?? 0));
  }

  /** Late Arrivals: number of distinct employees with at least one late arrival. */
  get affectedEmployeeCount(): number {
    const rows: any[] = this.reportData?.rows ?? [];
    return new Set(rows.map(r => r.employeeCode)).size;
  }

  /** Late Arrivals: average minutes late across all incidents. */
  get avgLateMinutes(): number {
    const rows: any[] = this.reportData?.rows ?? [];
    return this.avg(rows.map(r => r.lateByMinutes ?? 0));
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  leaveTypeColor(type: string): string {
    const map: Record<string, string> = {
      CasualLeave: '#4f46e5', SickLeave: '#ef4444', EarnedLeave: '#10b981',
      MaternityLeave: '#ec4899', PaternityLeave: '#3b82f6', CompOffLeave: '#f59e0b',
      UnpaidLeave: '#64748b', BereavementLeave: '#7c3aed'
    };
    return map[type] ?? '#94a3b8';
  }

  agingClass(d: number): string {
    return d <= 2 ? 'aging-green' : d <= 5 ? 'aging-amber' : 'aging-red';
  }

  trendMax(months: any[]): number {
    return Math.max(...(months ?? []).map((m: any) => m.totalDays ?? 0), 1);
  }

  exportCSV() {
    const rows = this.allRows;
    if (!rows.length) { return; }
    const headers = Object.keys(rows[0]);
    const csv = [
      headers.join(','),
      ...rows.map(r => headers.map(h => `"${String(r[h] ?? '').replace(/"/g,'""')}"`).join(','))
    ].join('\n');
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([csv], { type: 'text/csv' }));
    // Build filename based on what filters are active for this report type
    const dateSuffix = this.showMonthFilter
      ? `${this.selectedYear}-${String(this.selectedMonth).padStart(2,'0')}`
      : this.showYearFilter ? `${this.selectedYear}` : 'all';
    a.download = `${this.activeReport}-${dateSuffix}.csv`;
    a.click();
  }
}
