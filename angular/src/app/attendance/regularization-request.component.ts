import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService,PermissionService } from '@abp/ng.core';

interface RegRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  employeeCode: string;
  attendanceDate: string;
  requestedCheckIn: string | null;
  requestedCheckOut: string | null;
  reason: string;
  status: string; // Pending | Approved | Rejected
  reviewedBy: string | null;
  reviewedAt: string | null;
  reviewerRemarks: string;
  attendanceLogId: string | null;
  creationTime: string;
}

interface Toast { id: number; type: 'success' | 'error' | 'info'; message: string; }

@Component({
  selector: 'app-regularization-request',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './regularization-request.component.html',
  // styleUrl: './regularization-request.component.scss',
})
export class RegularizationRequestComponent implements OnInit {
  activeTab: 'my' | 'team' = 'my';

  // ── My Requests ───────────────────────────────────────────────────────────
  myRequests: RegRequest[] = [];
  myLoading = false;
  myFilter = '';

  // ── Team Requests ─────────────────────────────────────────────────────────
  teamRequests: RegRequest[] = [];
  teamLoading = false;
  teamFilter = '';

  // ── Create / Edit modal ───────────────────────────────────────────────────
  showForm = false;
  editingRequest: RegRequest | null = null;
  submitting = false;
  form: any = {
    attendanceDate: '',
    requestedCheckIn: '',
    requestedCheckOut: '',
    reason: '',
  };
  formErrors: Record<string, string> = {};

  // ── Approve / Reject ──────────────────────────────────────────────────────
  reviewTarget: RegRequest | null = null;
  reviewAction: 'approve' | 'reject' | null = null;
  reviewRemarks = '';
  reviewError = '';
  reviewing = false;

  toasts: Toast[] = [];
  canTeamRegularize = false;

  // Instance-level counter — safe if component is mounted multiple times
  private _toastId = 0;
  private makeToast(type: Toast['type'], message: string): Toast {
    return { id: ++this._toastId, type, message };
  }

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.loadMy();
    this.canTeamRegularize = this.permission.getGrantedPolicy('ArielHR.Inbox.Regularization.ApproveReject');

  }

  // ── Tab switch ────────────────────────────────────────────────────────────
  switchTab(tab: 'my' | 'team') {
    this.activeTab = tab;
    // Always reload on tab switch to pick up filter changes and new data
    if (tab === 'my') this.loadMy();
    if (tab === 'team') this.loadTeam();
  }

  // ── Load ──────────────────────────────────────────────────────────────────
  loadMy() {
    this.myLoading = true;
    const params: any = { teamView: false, maxResultCount: 200 };
    if (this.myFilter) params.status = this.myFilter;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/regularization-request', params })
      .subscribe({
        next: r => { this.myRequests = r.items || []; this.myLoading = false; },
        error: () => { this.myLoading = false; }
      });
  }

  loadTeam() {
    this.teamLoading = true;
    const params: any = { teamView: true, maxResultCount: 200 };
    if (this.teamFilter) params.status = this.teamFilter;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/regularization-request', params })
      .subscribe({
        next: r => { this.teamRequests = r.items || []; this.teamLoading = false; },
        error: () => { this.teamLoading = false; }
      });
  }

  // ── Create / Edit ─────────────────────────────────────────────────────────
  openNew() {
    this.editingRequest = null;
    this.form = { attendanceDate: '', requestedCheckIn: '', requestedCheckOut: '', reason: '' };
    this.formErrors = {};
    this.showForm = true;
  }

  openEdit(r: RegRequest) {
    this.editingRequest = r;
    this.form = {
      attendanceDate: r.attendanceDate?.split('T')[0] ?? '',
      requestedCheckIn: r.requestedCheckIn ? this.toTimeInput(r.requestedCheckIn) : '',
      requestedCheckOut: r.requestedCheckOut ? this.toTimeInput(r.requestedCheckOut) : '',
      reason: r.reason,
    };
    this.formErrors = {};
    this.showForm = true;
  }

  private toTimeInput(dt: string): string {
    // dt is ISO datetime; extract HH:mm for <input type="time">
    try {
      const d = new Date(dt);
      const h = String(d.getHours()).padStart(2, '0');
      const m = String(d.getMinutes()).padStart(2, '0');
      return `${h}:${m}`;
    } catch { return ''; }
  }

  private buildDateTime(dateStr: string, timeStr: string): string | null {
    if (!dateStr || !timeStr) return null;
    return `${dateStr}T${timeStr}:00`;
  }

  validate(): boolean {
    this.formErrors = {};
    if (!this.form.attendanceDate) this.formErrors['attendanceDate'] = 'Attendance date is required.';
    if (!this.form.reason?.trim()) this.formErrors['reason'] = 'Reason is required.';
    if (this.form.requestedCheckIn && this.form.requestedCheckOut &&
        this.form.requestedCheckIn >= this.form.requestedCheckOut)
      this.formErrors['requestedCheckOut'] = 'Check-out must be after check-in.';
    return Object.keys(this.formErrors).length === 0;
  }

  save() {
    if (!this.validate()) return;
    this.submitting = true;
    const body = {
      attendanceDate: this.form.attendanceDate,
      requestedCheckIn: this.buildDateTime(this.form.attendanceDate, this.form.requestedCheckIn),
      requestedCheckOut: this.buildDateTime(this.form.attendanceDate, this.form.requestedCheckOut),
      reason: this.form.reason,
    };
    const req = this.editingRequest
      ? this.rest.request({ method: 'PUT', url: `/api/app/regularization-request/${this.editingRequest.id}`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/regularization-request', body });
    req.subscribe({
      next: () => {
        this.submitting = false;
        this.showForm = false;
        this.showToast('success', this.editingRequest ? 'Request updated.' : 'Regularization request submitted.');
        this.loadMy();
      },
      error: (err: any) => {
        this.submitting = false;
        this.showToast('error', err?.error?.error?.message || 'Failed to save request.');
      }
    });
  }

  canEdit(r: RegRequest) { return r.status === 'Pending'; }

  // ── Approve / Reject ──────────────────────────────────────────────────────
  openReview(r: RegRequest, action: 'approve' | 'reject') {
    this.reviewTarget = r;
    this.reviewAction = action;
    this.reviewRemarks = '';
    this.reviewError = '';
  }

  doReview() {
    if (this.reviewAction === 'reject' && !this.reviewRemarks.trim()) {
      this.reviewError = 'Please enter rejection remarks.';
      return;
    }
    if (!this.reviewTarget || !this.reviewAction) return;
    this.reviewing = true;
    const id = this.reviewTarget.id;
    const empName = this.reviewTarget.employeeName;
    const action = this.reviewAction;
    this.reviewTarget = null;
    this.reviewAction = null;
    this.rest.request({
      method: 'POST',
      url: `/api/app/regularization-request/${id}/${action}`,
      body: { remarks: this.reviewRemarks }
    }).subscribe({
      next: () => {
        this.reviewing = false;
        this.showToast('success', `Request ${action === 'approve' ? 'approved' : 'rejected'} for ${empName}.`);
        this.loadTeam();
      },
      error: (err: any) => {
        this.reviewing = false;
        this.showToast('error', err?.error?.error?.message || `Failed to ${action} request.`);
      }
    });
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  statusClass(s: string) {
    return {
      'bg-warning-subtle text-warning': s === 'Pending',
      'bg-success-subtle text-success': s === 'Approved',
      'bg-danger-subtle text-danger': s === 'Rejected',
    };
  }
  statusIcon(s: string) {
    return { 'fa-clock': s === 'Pending', 'fa-check-circle': s === 'Approved', 'fa-times-circle': s === 'Rejected' };
  }
  fmtTime(dt: string | null): string {
    if (!dt) return '—';
    try {
      const d = new Date(dt);
      return d.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit', hour12: true });
    } catch { return '—'; }
  }

  showToast(type: Toast['type'], message: string) {
    const t = this.makeToast(type, message);
    this.toasts.push(t);
    setTimeout(() => this.toasts = this.toasts.filter(x => x.id !== t.id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
