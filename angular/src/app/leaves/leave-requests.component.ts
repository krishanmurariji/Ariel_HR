import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';
import {
  LeaveRequestRow, Toast,
  leaveTypeLabel, leaveTypeColor, statusClass, statusIcon, makeToast
} from './leave-shared';

@Component({
  selector: 'app-leave-requests',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './leave-requests.component.html',
})
export class LeaveRequestsComponent implements OnInit {
  leaveTypeLabel = leaveTypeLabel;
  leaveTypeColor = leaveTypeColor;
  statusClass = statusClass;
  statusIcon = statusIcon;

  pendingLeaves: LeaveRequestRow[] = [];
  pendingTotal = 0;
  loading = false;

  // ── Pagination ───────────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): LeaveRequestRow[] {
    return this.pendingLeaves.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  rejectTarget: LeaveRequestRow | null = null;
  rejectRemarks = '';
  rejectError = '';
  rejecting = false;

  confirmApprove: LeaveRequestRow | null = null;
  approveRemarks = '';
  approving = false;

  toasts: Toast[] = [];

  constructor(private rest: RestService) {}

  ngOnInit() { this.load(); }

  load() {
    this.loading = true;
    this.page = 0;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/pending-leaves-for-manager', params: { maxResultCount: 200 } })
      .subscribe({
        next: r => {
          this.pendingLeaves = r.items || [];
          this.pendingTotal = r.totalCount ?? this.pendingLeaves.length;
          this.loading = false;
        },
        error: () => { this.loading = false; }
      });
  }

  askApprove(l: LeaveRequestRow) { this.confirmApprove = l; this.approveRemarks = ''; }

  doApprove() {
    if (!this.confirmApprove) return;
    this.approving = true;
    const id = this.confirmApprove.id;
    const name = this.confirmApprove.employeeName;
    const remarks = this.approveRemarks.trim();
    this.confirmApprove = null;
    this.rest.request({ method: 'POST', url: `/api/app/leave/${id}/approve-reject`, body: { status: 'Approved', remarks } })
      .subscribe({
        next: () => { this.approving = false; this.showToast('success', `Leave approved for ${name}.`); this.load(); },
        error: (err: any) => { this.approving = false; this.showToast('error', err?.error?.error?.message || 'Approval failed.'); }
      });
  }

  openReject(l: LeaveRequestRow) { this.rejectTarget = l; this.rejectRemarks = ''; this.rejectError = ''; }

  doReject() {
    if (!this.rejectRemarks.trim()) { this.rejectError = 'Please enter a rejection reason.'; return; }
    if (!this.rejectTarget) return;
    this.rejecting = true;
    const id = this.rejectTarget.id;
    const name = this.rejectTarget.employeeName;
    this.rejectTarget = null;
    this.rest.request({ method: 'POST', url: `/api/app/leave/${id}/approve-reject`, body: { status: 'Rejected', remarks: this.rejectRemarks } })
      .subscribe({
        next: () => { this.rejecting = false; this.showToast('success', `Leave rejected for ${name}.`); this.load(); },
        error: (err: any) => { this.rejecting = false; this.showToast('error', err?.error?.error?.message || 'Rejection failed.'); }
      });
  }

  showToast(type: Toast['type'], message: string) {
    const t = makeToast(type, message);
    this.toasts.push(t);
    setTimeout(() => this.toasts = this.toasts.filter(x => x.id !== t.id), 4000);
  }

  dismissToast(id: number) {
    this.toasts = this.toasts.filter(t => t.id !== id);
  }
}
