import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

interface JobOpening {
  id: string;
  title: string;
  jobCode: string;
  status: string;
  vacancyCount: number;
  applicationCount: number;
}

interface JobApplication {
  id: string;
  jobOpeningId: string;
  jobTitle?: string;
  jobCode?: string;
  employeeId: string;
  employeeName?: string;
  employeeEmail?: string;
  status: string;
  applicationDate: string;
  interviewNotes?: string;
  creationTime?: string;
}

@Component({
  selector: 'app-job-application',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './job-application.component.html',
  styleUrl: './job-application.component.scss',
})
export class JobApplicationComponent implements OnInit {

  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canActivateDeactivate = false;

  // ── Data ──────────────────────────────────────────────────────────────────
  applications: JobApplication[] = [];
  loading = false;
  totalCount = 0;

  // ── Pagination (client-side) ────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): JobApplication[] {
    return this.applications.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  // ── Filters ───────────────────────────────────────────────────────────────
  searchText = '';
  filterStatus = '';
  filterJobId = '';

  // ── Lookups ───────────────────────────────────────────────────────────────
  jobOpenings: JobOpening[] = [];
  employees: any[] = [];
  assignedClosedOpening: any = null; // editing: opening that is now Closed/OnHold
  private employedCandidateIds = new Set<string>(); // candidates converted to employees

  // ── Form ──────────────────────────────────────────────────────────────────
  showForm = false;
  editingId: string | null = null;
  form: any = this.emptyForm();
  formError = '';
  saving = false;

  // ── Status update panel ───────────────────────────────────────────────────
  showStatusPanel = false;
  statusTarget: JobApplication | null = null;
  statusForm: any = { status: '', interviewNotes: '' };
  savingStatus = false;

  // ── Delete ────────────────────────────────────────────────────────────────
  confirmDelete: JobApplication | null = null;

  // ── Toast ─────────────────────────────────────────────────────────────────
  toasts: { id: number; type: string; message: string }[] = [];
  private _tid = 0;

  readonly applicationStatuses = [
    'Applied', 'Shortlisted', 'InterviewScheduled',
    'InterviewDone', 'Offered', 'Hired', 'Rejected', 'Withdrawn'
  ];

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobApplications.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobApplications.Edit');
    this.canActivateDeactivate = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobApplications.Delete');
    this.loadLookups();
    this.loadApplications();
  }

  // ── Toast ─────────────────────────────────────────────────────────────────
  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.dismissToast(id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }

  // ── Lookups ───────────────────────────────────────────────────────────────
  loadLookups() {
    // Load open job openings for filter & form
    this.rest.request<any, any>({
      method: 'GET',
      url: '/api/app/recruitment/job-openings',
      params: { maxResultCount: 200, skipCount: 0, status: 'Open' }  // only Open positions
    }).subscribe({ next: r => this.jobOpenings = r.items || [], error: () => {} });

    // Load only candidates for the "Add Application" dropdown
    this.rest.request<any, any>({
      method: 'GET',
      url: '/api/app/employee',
      params: { maxResultCount: 1000, isCandidate: true }
    }).subscribe({
      next: r => {
        this.employees = (r.items || []).map((e: any) => ({
          id: e.id,
          fullName: `${e.firstName} ${e.lastName}`,
          email: e.email,
          isCandidate: e.isCandidate,
        }));
      },
      error: () => {}
    });

    // Load active employees (non-candidates) to detect converted candidates
    this.rest.request<any, any>({
      method: 'GET',
      url: '/api/app/employee',
      params: { maxResultCount: 1000, isCandidate: false }
    }).subscribe({
      next: r => {
        this.employedCandidateIds = new Set((r.items || []).map((e: any) => e.id as string));
      },
      error: () => {}
    });
  }

  // ── Load ──────────────────────────────────────────────────────────────────
  loadApplications() {
    this.loading = true;
    this.page = 0;
    // Fetch a large batch in one shot; pagination is handled client-side from here on.
    const params: any = {
      maxResultCount: 500,
      skipCount: 0,
    };
    if (this.filterStatus)  params.status = this.filterStatus;
    if (this.filterJobId)   params.jobOpeningId = this.filterJobId;

    // FIXED URL: GetJobApplicationsAsync maps to plural 'job-applications'
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/recruitment/job-applications', params }).subscribe({
      next: r => {
        this.applications = r.items || [];
        this.totalCount = r.totalCount ?? r.items?.length ?? 0;
        this.loading = false;
      },
      error: () => { this.loading = false; this.showToast('error', 'Failed to load applications.'); }
    });
  }

  // ── Form ──────────────────────────────────────────────────────────────────
  openForm(app?: JobApplication) {
    this.editingId = app?.id ?? null;
    this.form = app ? { ...app } : this.emptyForm();
    this.formError = '';
    this.assignedClosedOpening = null;
    this.showForm = true;

    // When editing, resolve the assigned opening so it shows in the disabled select
    if (app?.jobOpeningId) {
      const inOpen = this.jobOpenings.some(j => j.id === app.jobOpeningId);
      if (!inOpen) {
        // Opening is not in the Open list — fetch it so we can render it as a disabled option
        this.rest.request<any, any>({ method: 'GET', url: `/api/app/recruitment/${app.jobOpeningId}/job-opening` })
          .subscribe({ next: j => { if (j && j.status !== 'Open') this.assignedClosedOpening = j; }, error: () => {} });
      }
    }
  }

  closeForm() { this.showForm = false; this.formError = ''; this.assignedClosedOpening = null; }

  saveApplication() {
    if (!this.form.jobOpeningId) { this.formError = 'Job opening is required.'; return; }
    if (!this.form.employeeId)   { this.formError = 'Employee is required.'; return; }

    this.saving = true;
    const body = { ...this.form };
    
    // FIXED URL: {id} goes before the entity name in ABP convention
    const url    = this.editingId ? `/api/app/recruitment/${this.editingId}/job-application` : '/api/app/recruitment/job-application';
    const method = this.editingId ? 'PUT' : 'POST';

    this.rest.request({ method, url, body }).subscribe({
      next: () => {
        this.saving = false;
        this.closeForm();
        this.showToast('success', `Application ${this.editingId ? 'updated' : 'created'} successfully.`);
        this.loadApplications();
      },
      error: (err: any) => {
        this.saving = false;
        this.formError = err?.error?.error?.message || 'Could not save application.';
      }
    });
  }

  // ── Status Panel ──────────────────────────────────────────────────────────
  openStatusPanel(app: JobApplication) {
    this.statusTarget = app;
    this.statusForm = { status: app.status, interviewNotes: app.interviewNotes || '' };
    this.showStatusPanel = true;
  }

  closeStatusPanel() { this.showStatusPanel = false; this.statusTarget = null; }

  saveStatus() {
    if (!this.statusTarget) return;
    this.savingStatus = true;
    const id = this.statusTarget.id;

    // FIXED URL: UpdateApplicationStatusAsync maps to /application-status
    this.rest.request({
      method: 'PUT',
      url: `/api/app/recruitment/${id}/application-status`,
      body: this.statusForm
    }).subscribe({
      next: (r: any) => {
        if (this.statusTarget) {
          this.statusTarget.status = r.status;
          this.statusTarget.interviewNotes = r.interviewNotes;
        }
        this.savingStatus = false;
        this.closeStatusPanel();
        this.showToast('success', `Status updated to ${this.statusForm.status}.`);
        this.loadApplications();
      },
      error: (err: any) => {
        this.savingStatus = false;
        this.showToast('error', err?.error?.error?.message || 'Status update failed.');
      }
    });
  }

  // ── Delete ────────────────────────────────────────────────────────────────
  askDelete(app: JobApplication) { this.confirmDelete = app; }
  doDelete() {
    if (!this.confirmDelete) return;
    const id = this.confirmDelete.id;
    this.confirmDelete = null;
        this.rest.request({ method: 'DELETE', url: `/api/app/recruitment/${id}/job-application` }).subscribe({
      next: () => { this.showToast('success', 'Application removed.'); this.loadApplications(); },
      error: () => this.showToast('error', 'Delete failed.')
    });
  }

  // ── Employed check ────────────────────────────────────────────────────────
  isEmployed(app: JobApplication): boolean {
    return this.employedCandidateIds.has(app.employeeId);
  }

  // ── Badges ────────────────────────────────────────────────────────────────
  statusBadge(s: string): string {
    const m: any = {
      Applied: 'bg-info-subtle text-info',
      Shortlisted: '',
      InterviewScheduled: 'bg-warning-subtle text-warning',
      InterviewDone: 'bg-info-subtle text-info',
      Offered: 'bg-warning-subtle text-warning',
      Hired: 'bg-success-subtle text-success',
      Rejected: 'bg-danger-subtle text-danger',
      Withdrawn: 'bg-secondary-subtle text-secondary'
    };
    return m[s] ?? 'bg-info-subtle text-info';
  }

  // Shortlisted has no direct Bootstrap subtle-color utility; supply it as inline style.
  statusBadgeStyle(s: string): { [key: string]: string } {
    return s === 'Shortlisted' ? { background: '#ede9fe', color: '#6d28d9' } : {};
  }

  private emptyForm(): any {
    return { jobOpeningId: '', employeeId: '', status: 'Applied', interviewNotes: '' };
  }
}