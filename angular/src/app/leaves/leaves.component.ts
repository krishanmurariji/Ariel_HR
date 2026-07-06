import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

interface LeaveRequestRow {
  id: string;
  employeeId: string;
  employeeName: string;
  employeeCode: string;
  leaveType: string;
  fromDate: string;
  toDate: string;
  numberOfDays: number;
  reason: string;
  status: string;
  approverRemarks: string;
  approvedAt?: string;
  creationTime: string;
  isHalfDay?: boolean;
  halfDayType?: string;
}

interface LeaveBalance {
  id?: string;
  employeeId?: string;
  employeeName?: string;
  employeeCode?: string;
  leaveType: string;
  year?: number;
  allocated: number;
  taken: number;
  pending: number;
  available: number;
}

@Component({
  selector: 'app-leaves',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './leaves.component.html',
  styleUrl: './leaves.component.scss',
})
export class LeavesComponent implements OnInit {
  activeTab: 'requests' | 'apply' | 'balances' = 'apply';

  // Tab 1 — manager view
  pendingLeaves: LeaveRequestRow[] = [];
  pendingTotal = 0;
  pendingLoading = false;
  isManager = false;
  rejectModal = false;
  rejectTarget: LeaveRequestRow | null = null;
  rejectRemarks = '';

  // ── Pagination (Leave Requests tab) ─────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): LeaveRequestRow[] {
    return this.pendingLeaves.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  // Tab 2 — my leaves
  myLeaves: LeaveRequestRow[] = [];
  myTotal = 0;
  myLoading = false;

  // ── Pagination (My Leaves tab) ──────────────────────────────────────────────
  myPage = 0;
  myPageSize = 15;

  get pagedMyLeaves(): LeaveRequestRow[] {
    return this.myLeaves.slice(this.myPage * this.myPageSize, (this.myPage + 1) * this.myPageSize);
  }
  balances: LeaveBalance[] = [];
  showApplyForm = false;
  editingLeave: LeaveRequestRow | null = null;
  applyForm: any = { leaveType: 'CasualLeave', fromDate: '', toDate: '', isHalfDay: false, halfDayType: '', reason: '' };

  readonly LEAVE_TYPES = [
    { value: 'CasualLeave', label: 'Casual Leave' },
    { value: 'SickLeave', label: 'Sick Leave' },
    { value: 'EarnedLeave', label: 'Earned Leave' },
    { value: 'MaternityLeave', label: 'Maternity Leave' },
    { value: 'PaternityLeave', label: 'Paternity Leave' },
    { value: 'CompOffLeave', label: 'Compensatory Off' },
    { value: 'UnpaidLeave', label: 'Unpaid Leave' },
    { value: 'BereavementLeave', label: 'Bereavement Leave' },
  ];

  constructor(private rest: RestService) {}

  ngOnInit() {
    this.loadMyLeaves();
    this.loadBalances();
    this.loadPendingForManager();
  }

  loadPendingForManager() {
    this.pendingLoading = true;
    this.page = 0;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/pending-leaves-for-manager', params: { maxResultCount: 100 } })
      .subscribe({
        next: r => {
          this.pendingLeaves = r.items || [];
          this.pendingTotal = r.totalCount ?? this.pendingLeaves.length;
          // Show the Requests tab regardless — empty state is handled in template.
          // Hiding the tab when there are 0 pending requests is wrong: managers
          // with no pending items would lose access to approve/reject.
          this.isManager = true;
          this.pendingLoading = false;
        },
        error: () => { this.pendingLoading = false; this.isManager = false; }
      });
  }

  approveLeave(leave: LeaveRequestRow) {
    this.rest.request({ method: 'POST', url: `/api/app/leave/${leave.id}/approve-reject`, body: { status: 'Approved', remarks: '' } })
      .subscribe({ next: () => this.loadPendingForManager(), error: () => {} });
  }

  openRejectModal(leave: LeaveRequestRow) { this.rejectTarget = leave; this.rejectRemarks = ''; this.rejectModal = true; }

  submitReject() {
    if (!this.rejectTarget) return;
    this.rest.request({ method: 'POST', url: `/api/app/leave/${this.rejectTarget.id}/approve-reject`, body: { status: 'Rejected', remarks: this.rejectRemarks } })
      .subscribe({ next: () => { this.rejectModal = false; this.rejectTarget = null; this.loadPendingForManager(); }, error: () => {} });
  }

  loadMyLeaves() {
    this.myLoading = true;
    this.myPage = 0;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/my-leaves', params: { maxResultCount: 50 } })
      .subscribe({
        next: r => { this.myLeaves = r.items || []; this.myTotal = r.totalCount ?? this.myLeaves.length; this.myLoading = false; },
        error: () => { this.myLoading = false; }
      });
  }

  loadBalances() {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/my-balances' })
      .subscribe({ next: r => this.balances = r || [], error: () => {} });
  }

  openApplyForm() {
    this.editingLeave = null;
    this.applyForm = { leaveType: 'CasualLeave', fromDate: '', toDate: '', isHalfDay: false, halfDayType: '', reason: '' };
    this.showApplyForm = true;
  }

  editLeave(leave: LeaveRequestRow) {
    this.editingLeave = leave;
    this.applyForm = { leaveType: leave.leaveType, fromDate: leave.fromDate?.split('T')[0] ?? '', toDate: leave.toDate?.split('T')[0] ?? '', isHalfDay: leave.isHalfDay ?? false, halfDayType: leave.halfDayType ?? 'FirstHalf', reason: leave.reason };
    this.showApplyForm = true;
  }

  submitLeave() {
    if (!this.applyForm.fromDate) { alert('Please select a start date.'); return; }
    if (!this.applyForm.reason?.trim()) { alert('Please enter a reason for leave.'); return; }
    if (!this.applyForm.toDate) this.applyForm.toDate = this.applyForm.fromDate;
    const body = { ...this.applyForm };
    const req = this.editingLeave
      ? this.rest.request({ method: 'PUT', url: `/api/app/leave/${this.editingLeave.id}/leave`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/leave/apply', body });
    req.subscribe({
      next: () => {
        const wasEditing = !!this.editingLeave;
        this.showApplyForm = false;
        this.editingLeave = null;
        this.loadMyLeaves();
        this.loadBalances();
      },
      error: () => {}
    });
  }

  cancelLeave(leave: LeaveRequestRow) {
    if (!confirm('Cancel this leave request?')) return;
    this.rest.request({ method: 'POST', url: `/api/app/leave/${leave.id}/cancel`, body: {} })
      .subscribe({ next: () => { this.loadMyLeaves(); this.loadBalances(); }, error: () => {} });
  }

  canEdit(l: LeaveRequestRow) { return l.status === 'Pending'; }
  canCancel(l: LeaveRequestRow) { return l.status === 'Pending'; }

  statusBadgeClass(s: string) {
    switch (s) {
      case 'Pending':   return 'pill-pending';
      case 'Approved':  return 'pill-approved';
      case 'Rejected':  return 'pill-rejected';
      case 'Cancelled': return 'pill-cancelled';
      default: return 'pill-pending';
    }
  }

  balanceColor(b: LeaveBalance) {
    const pct = b.allocated > 0 ? b.available / b.allocated : 1;
    return pct <= 0.2 ? 'danger' : pct <= 0.5 ? 'warning' : 'success';
  }

  leaveTypeLabel(val: string) {
    return this.LEAVE_TYPES.find(t => t.value === val)?.label ?? val;
  }

  // ── Tab 3: Leave Balance Management ────────────────────────────────────────

  allBalances: LeaveBalance[] = [];
  allBalancesTotal = 0;
  balancesLoading = false;
  filterBalanceYear = new Date().getFullYear();
  filterBalanceEmpSearch = '';
  employees: any[] = [];

  // Bulk allocate
  showBulkAllocate = false;
  bulkForm: Record<string, number> = {
    year: new Date().getFullYear(),
    casualLeave: 12, sickLeave: 6, earnedLeave: 15,
    maternityLeave: 180, paternityLeave: 7,
    compOffLeave: 0, unpaidLeave: 0, bereavementLeave: 3,
  };
  bulkSaving = false;
  bulkResult = '';

  // Single allocate
  showAllocateForm = false;
  allocateForm = { employeeId: '', leaveType: 'CasualLeave', year: new Date().getFullYear(), allocated: 0 };
  allocateSaving = false;

  // ── Pagination (Balance Management tab) ─────────────────────────────────────
  balancesPage = 0;
  balancesPageSize = 15;

  get pagedBalances(): LeaveBalance[] {
    return this.allBalances.slice(this.balancesPage * this.balancesPageSize, (this.balancesPage + 1) * this.balancesPageSize);
  }

  loadAllBalances() {
    this.balancesLoading = true;
    this.balancesPage = 0;
    const params: any = { maxResultCount: 200, year: this.filterBalanceYear };
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/balances', params })
      .subscribe({
        next: r => {
          this.allBalances = r.items || [];
          this.allBalancesTotal = r.totalCount ?? this.allBalances.length;
          this.balancesLoading = false;
        },
        error: () => { this.balancesLoading = false; }
      });
  }

  loadEmployeeLookup() {
    if (this.employees.length) return;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/employee', params: { maxResultCount: 500, isCandidate: false } })
      .subscribe({ next: r => this.employees = r.items || [], error: () => {} });
  }

  submitBulkAllocate() {
    this.bulkSaving = true;
    this.bulkResult = '';
    this.rest.request<any, any>({ method: 'POST', url: '/api/app/leave/bulk-allocate', body: this.bulkForm })
      .subscribe({
        next: count => {
          this.bulkResult = `${count} balance record(s) created.`;
          this.bulkSaving = false;
          this.loadAllBalances();
          this.loadBalances();
        },
        error: () => { this.bulkSaving = false; this.bulkResult = 'Error — please try again.'; }
      });
  }

  submitAllocate() {
    this.allocateSaving = true;
    this.rest.request<any, any>({ method: 'POST', url: '/api/app/leave/allocate', body: this.allocateForm })
      .subscribe({
        next: () => {
          this.allocateSaving = false;
          this.showAllocateForm = false;
          this.loadAllBalances();
        },
        error: () => { this.allocateSaving = false; }
      });
  }

  deleteBalance(b: LeaveBalance) {
    if (!b.id || !confirm(`Delete ${this.leaveTypeLabel(b.leaveType)} balance for ${b.employeeName}?`)) return;
    this.rest.request({ method: 'DELETE', url: `/api/app/leave/${b.id}/balance` })
      .subscribe({ next: () => this.loadAllBalances(), error: () => {} });
  }

  onBalancesTabOpen() {
    this.loadAllBalances();
    this.loadEmployeeLookup();
  }
}
