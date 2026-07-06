import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import {
  LeaveRequestRow, LeaveBalance, Toast,
  LEAVE_TYPES, leaveTypeLabel, leaveTypeColor, statusClass, statusIcon, balanceColor, makeToast
} from './leave-shared';

@Component({
  selector: 'app-leave-apply',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './leave-apply.component.html',
})
export class LeaveApplyComponent implements OnInit {
  readonly LEAVE_TYPES = LEAVE_TYPES;
  leaveTypeLabel = leaveTypeLabel;
  leaveTypeColor = leaveTypeColor;
  statusClass = statusClass;
  statusIcon = statusIcon;
  balanceColor = balanceColor;

  myLeaves: LeaveRequestRow[] = [];
  myTotal = 0;
  myLoading = false;
  balances: LeaveBalance[] = [];
  balancesLoading = false;

  filterStatus = '';
  showApplyForm = false;
  editingLeave: LeaveRequestRow | null = null;
  submitting = false;
  applyForm: any = { leaveType: 'CasualLeave', fromDate: '', toDate: '', isHalfDay: false, halfDayType: 'FirstHalf', reason: '' };
  formErrors: Record<string, string> = {};

  // Confirm cancel
  confirmCancel: LeaveRequestRow | null = null;

  // Toasts
  toasts: Toast[] = [];

  constructor(private rest: RestService) {}

  ngOnInit() {
    this.loadMyLeaves();
    this.loadBalances();
  }

  loadMyLeaves() {
    this.myLoading = true;
    const params: any = { maxResultCount: 100 };
    if (this.filterStatus) params.status = this.filterStatus;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/my-leaves', params })
      .subscribe({
        next: r => { this.myLeaves = r.items || []; this.myTotal = r.totalCount ?? this.myLeaves.length; this.myLoading = false; },
        error: () => { this.myLoading = false; }
      });
  }

  loadBalances() {
    this.balancesLoading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/my-balances' })
      .subscribe({ next: r => { this.balances = r || []; this.balancesLoading = false; }, error: () => { this.balancesLoading = false; } });
  }

  get filteredLeaves(): LeaveRequestRow[] {
    if (!this.filterStatus) return this.myLeaves;
    return this.myLeaves.filter(l => l.status === this.filterStatus);
  }

  openApplyForm() {
    this.editingLeave = null;
    this.applyForm = { leaveType: 'CasualLeave', fromDate: '', toDate: '', isHalfDay: false, halfDayType: 'FirstHalf', reason: '' };
    this.formErrors = {};
    this.showApplyForm = true;
  }

  editLeave(leave: LeaveRequestRow) {
    this.editingLeave = leave;
    this.applyForm = {
      leaveType: leave.leaveType,
      fromDate: leave.fromDate?.split('T')[0] ?? '',
      toDate: leave.toDate?.split('T')[0] ?? '',
      isHalfDay: leave.isHalfDay ?? false,
      halfDayType: leave.halfDayType ?? 'FirstHalf',
      reason: leave.reason
    };
    this.formErrors = {};
    this.showApplyForm = true;
  }

  validate(): boolean {
    this.formErrors = {};
    if (!this.applyForm.fromDate) this.formErrors['fromDate'] = 'From date is required';
    if (!this.applyForm.reason?.trim()) this.formErrors['reason'] = 'Reason is required';
    if (this.applyForm.toDate && this.applyForm.toDate < this.applyForm.fromDate)
      this.formErrors['toDate'] = 'To date cannot be before from date';
    return Object.keys(this.formErrors).length === 0;
  }

  submitLeave() {
    if (!this.validate()) return;
    if (!this.applyForm.toDate) this.applyForm.toDate = this.applyForm.fromDate;
    this.submitting = true;
    const body = { ...this.applyForm };
    const req = this.editingLeave
      ? this.rest.request({ method: 'PUT', url: `/api/app/leave/${this.editingLeave.id}/leave`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/leave/apply', body });
    req.subscribe({
      next: () => {
        const wasEditing = !!this.editingLeave; // capture BEFORE nulling
        this.submitting = false;
        this.showApplyForm = false;
        this.editingLeave = null;
        this.showToast('success', wasEditing ? 'Leave request updated.' : 'Leave request submitted successfully.');
        this.loadMyLeaves();
        this.loadBalances();
      },
      error: (err: any) => {
        this.submitting = false;
        this.showToast('error', err?.error?.error?.message || 'Failed to submit leave request.');
      }
    });
  }

  askCancelLeave(leave: LeaveRequestRow) { this.confirmCancel = leave; }

  confirmCancelLeave() {
    if (!this.confirmCancel) return;
    const id = this.confirmCancel.id;
    this.confirmCancel = null;
    this.rest.request({ method: 'POST', url: `/api/app/leave/${id}/cancel`, body: {} })
      .subscribe({
        next: () => { this.showToast('success', 'Leave request cancelled.'); this.loadMyLeaves(); this.loadBalances(); },
        error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to cancel.')
      });
  }

  canEdit(l: LeaveRequestRow) { return l.status === 'Pending'; }
  canCancel(l: LeaveRequestRow) { return l.status === 'Pending'; }

  showToast(type: Toast['type'], message: string) {
    const t = makeToast(type, message);
    this.toasts.push(t);
    setTimeout(() => this.toasts = this.toasts.filter(x => x.id !== t.id), 4000);
  }

  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }

  get today(): string {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`;
  }
}
