import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import {
  LeaveBalance, Toast,
  LEAVE_TYPES, leaveTypeLabel, leaveTypeColor, balanceColor, makeToast
} from './leave-shared';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

@Component({
  selector: 'app-leave-balances',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './leave-balances.component.html',
})
export class LeaveBalancesComponent implements OnInit {
  readonly LEAVE_TYPES = LEAVE_TYPES;
  leaveTypeLabel = leaveTypeLabel;
  leaveTypeColor = leaveTypeColor;
  balanceColor = balanceColor;

  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  allBalances: LeaveBalance[] = [];
  total = 0;
  loading = false;
  filterYear = new Date().getFullYear();
  filterEmp = '';

  employees: any[] = [];
  empLoaded = false;

  showBulkModal = false;
  bulkForm: Record<string, number> = {
    year: new Date().getFullYear(),
    casualLeave: 12, sickLeave: 6, earnedLeave: 15,
    maternityLeave: 180, paternityLeave: 7,
    compOffLeave: 0, unpaidLeave: 0, bereavementLeave: 3,
  };
  bulkSaving = false;
  bulkResult = '';
  bulkResultType: 'success' | 'error' = 'success';

  showAllocateModal = false;
  editingBalance: LeaveBalance | null = null;
  allocateForm = { employeeId: '', leaveType: 'CasualLeave', year: new Date().getFullYear(), allocated: 0 };
  allocateErrors: Record<string, string> = {};
  allocateSaving = false;

  confirmDelete: LeaveBalance | null = null;
  deleting = false;

  toasts: Toast[] = [];

  readonly BULK_TYPES = [
    { key: 'casualLeave',      label: 'Casual Leave' },
    { key: 'sickLeave',        label: 'Sick Leave' },
    { key: 'earnedLeave',      label: 'Earned Leave' },
    { key: 'maternityLeave',   label: 'Maternity Leave' },
    { key: 'paternityLeave',   label: 'Paternity Leave' },
    { key: 'compOffLeave',     label: 'Comp Off' },
    { key: 'unpaidLeave',      label: 'Unpaid Leave' },
    { key: 'bereavementLeave', label: 'Bereavement Leave' },
  ];

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.LeaveBalance.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.LeaveBalance.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.LeaveBalance.Delete');
    this.loadBalances();
  }

  loadBalances() {
    this.loading = true;
    this.page = 0;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/balances', params: { maxResultCount: 500, year: this.filterYear } })
      .subscribe({
        next: r => { this.allBalances = r.items || []; this.total = r.totalCount ?? this.allBalances.length; this.loading = false; },
        error: () => { this.loading = false; }
      });
  }

  get filteredBalances(): LeaveBalance[] {
    if (!this.filterEmp) return this.allBalances;
    const q = this.filterEmp.toLowerCase();
    return this.allBalances.filter(b => b.employeeName?.toLowerCase().includes(q) || b.employeeCode?.toLowerCase().includes(q));
  }

  // ── Pagination ───────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get pagedBalances(): LeaveBalance[] {
    return this.filteredBalances.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  onSearchChange(): void {
    this.page = 0;
  }

  loadEmployees() {
    if (this.empLoaded) return;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/employee', params: { maxResultCount: 500, isCandidate: false } })
      .subscribe({ next: r => { this.employees = r.items || []; this.empLoaded = true; }, error: () => {} });
  }

  openBulk() { this.bulkForm['year'] = this.filterYear; this.bulkResult = ''; this.showBulkModal = true; }
  openAllocate() { this.loadEmployees(); this.editingBalance = null; this.allocateForm = { employeeId: '', leaveType: 'CasualLeave', year: this.filterYear, allocated: 0 }; this.allocateErrors = {}; this.showAllocateModal = true; }

  openEdit(b: LeaveBalance) {
    this.editingBalance = b;
    this.allocateForm = { employeeId: b.employeeId ?? '', leaveType: b.leaveType, year: b.year ?? this.filterYear, allocated: b.allocated };
    this.allocateErrors = {};
    this.showAllocateModal = true;
  }

  submitBulk() {
    // Set any empty/null inputs to 0 before saving
    this.BULK_TYPES.forEach(t => {
      if (this.bulkForm[t.key] === null || this.bulkForm[t.key] === undefined ||
          (this.bulkForm[t.key] as any) === '') {
        this.bulkForm[t.key] = 0;
      }
    });
    this.bulkSaving = true; this.bulkResult = '';
    this.rest.request<any, any>({ method: 'POST', url: '/api/app/leave/bulk-allocate', body: this.bulkForm })
      .subscribe({
        next: count => { this.bulkSaving = false; this.bulkResult = `${count} balance record(s) created successfully.`; this.bulkResultType = 'success'; this.loadBalances(); },
        error: (err: any) => { this.bulkSaving = false; this.bulkResult = err?.error?.error?.message || 'Bulk allocation failed.'; this.bulkResultType = 'error'; }
      });
  }

  validateAllocate(): boolean {
    this.allocateErrors = {};
    if (!this.allocateForm.employeeId) this.allocateErrors['emp'] = 'Select an employee';
    if (!this.allocateForm.allocated || this.allocateForm.allocated < 0) this.allocateErrors['days'] = 'Enter a valid number of days';
    return Object.keys(this.allocateErrors).length === 0;
  }

  submitAllocate() {
    if (!this.validateAllocate()) return;
    this.allocateSaving = true;
    this.rest.request<any, any>({ method: 'POST', url: '/api/app/leave/allocate', body: this.allocateForm })
      .subscribe({
        next: () => { const msg = this.editingBalance ? 'Leave balance updated.' : 'Leave balance allocated.'; this.allocateSaving = false; this.showAllocateModal = false; this.editingBalance = null; this.showToast('success', msg); this.loadBalances(); },
        error: (err: any) => { this.allocateSaving = false; this.showToast('error', err?.error?.error?.message || 'Allocation failed.'); }
      });
  }

  askDelete(b: LeaveBalance) { this.confirmDelete = b; }

  doDelete() {
    if (!this.confirmDelete?.id) return;
    this.deleting = true;
    const id = this.confirmDelete.id;
    this.confirmDelete = null;
    this.rest.request({ method: 'DELETE', url: `/api/app/leave/${id}/balance` })
      .subscribe({
        next: () => { this.deleting = false; this.showToast('success', 'Balance record deleted.'); this.loadBalances(); },
        error: (err: any) => { this.deleting = false; this.showToast('error', err?.error?.error?.message || 'Delete failed.'); }
      });
  }

  showToast(type: Toast['type'], message: string) {
    const t = makeToast(type, message);
    this.toasts.push(t);
    setTimeout(() => this.toasts = this.toasts.filter(x => x.id !== t.id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
