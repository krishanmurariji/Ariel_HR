import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

// ── Types ──────────────────────────────────────────────────────────────────
interface JobOpening {
  id: string;
  title: string;
  jobCode: string;
  departmentId: string;
  departmentName?: string;
  designationId: string;
  designationName?: string;
  branchId?: string;
  branchName?: string;
  description?: string;
  requirements?: string;
  employmentType: string;
  vacancyCount: number;
  minExperienceYears?: number;
  maxExperienceYears?: number;
  minSalary?: number;
  maxSalary?: number;
  closingDate?: string;
  status: string;
  isPublished: boolean;
  applicationCount?: number;
  postedDate?: string;
}

@Component({
  selector: 'app-job-openings',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './job-openings.component.html',
})
export class JobOpeningsComponent implements OnInit {

  // ── Permissions ───────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canActivateDeactivate = false;

  // ── Data ──────────────────────────────────────────────────────────────────
  jobs: JobOpening[] = [];
  loading = false;
  searchText = '';
  filterStatus = '';
  filterEmploymentType = '';

  // ── Pagination (client-side) ─────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): JobOpening[] {
    return this.jobs.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  // ── Lookups ───────────────────────────────────────────────────────────────
  organizations: any[] = [];
  branches: any[] = [];
  allDesignations: any[] = [];
  private orgRoleMap = new Map<string, any[]>();

  // ── Form ──────────────────────────────────────────────────────────────────
  showForm = false;
  editingId: string | null = null;
  form: any = this.emptyForm();
  formError = '';
  fieldErrors: { [key: string]: string } = {};
  saving = false;

  // ── Validation rules ──────────────────────────────────────────────────────
  // Title: letters/numbers/basic punctuation, must contain at least one non-space char, 3–100 chars
  private readonly TITLE_REGEX = /^(?=.*\S)[A-Za-z0-9À-ÿ&()/,.'+\-\s]{3,100}$/;
  // Job Code: alphanumeric blocks separated by single hyphen/underscore, e.g. JOB-001, ENG_2026
  private readonly JOB_CODE_REGEX = /^[A-Za-z0-9]+(?:[-_][A-Za-z0-9]+)+$|^[A-Za-z0-9]{3,20}$/;
  // Money: non-negative number, up to 2 decimal places
  private readonly MONEY_REGEX = /^\d+(\.\d{1,2})?$/;
  // Whole non-negative number (experience years / vacancy count)
  private readonly INTEGER_REGEX = /^\d+$/;
  // Free text areas (description/requirements): must contain real content, not just whitespace/punctuation
  private readonly FREE_TEXT_REGEX = /^(?=.*[A-Za-z0-9]).{10,4000}$/s;

  // ── Delete ────────────────────────────────────────────────────────────────
  confirmDelete: JobOpening | null = null;

  // ── Toast ─────────────────────────────────────────────────────────────────
  toasts: { id: number; type: string; message: string }[] = [];
  private _tid = 0;

  readonly employmentTypes = ['FullTime', 'PartTime', 'Contract', 'Intern'];
  readonly statusOptions   = ['Open', 'OnHold', 'Closed'];
  readonly typeOptions     = ['FullTime', 'PartTime', 'Contract', 'Intern'];

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobOpenings.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobOpenings.Edit');
    this.canActivateDeactivate = this.permission.getGrantedPolicy('ArielHR.Recruitment.JobOpenings.Delete');
    this.loadLookups();
    this.loadJobs();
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
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/branch/lookup' })
      .subscribe({ next: r => this.branches = r || [], error: () => {} });

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/tree' }).subscribe({
      next: (tree: any[]) => { this.organizations = tree || []; },
      error: () => {
        this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/lookup' })
          .subscribe({ next: (flat: any[]) => { this.organizations = this.buildTree(flat || []); }, error: () => {} });
      }
    });
    // Designations are fully independent of departments — load all roles directly
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/designations' })
      .subscribe({ next: r => this.allDesignations = r || [], error: () => {} });
  }

  private seedRoles(nodes: any[]) {
    nodes?.forEach(n => {
      this.orgRoleMap.set(String(n.id), n.roles || []);
      if (n.children?.length) this.seedRoles(n.children);
    });
    this.computeAllDesignations();
  }

  private computeAllDesignations(): void {
    const seen = new Set<string>();
    const result: any[] = [];
    this.orgRoleMap.forEach(roles => {
      roles.forEach((r: any) => {
        if (!seen.has(String(r.id))) {
          seen.add(String(r.id));
          result.push(r);
        }
      });
    });
    this.allDesignations = result.sort((a, b) => (a.displayName || '').localeCompare(b.displayName || ''));
  }

  private buildTree(flat: any[]): any[] {
    const map = new Map<string, any>();
    flat.forEach(o => map.set(String(o.id), { ...o, children: [], roles: o.roles || [] }));
    const roots: any[] = [];
    map.forEach(node => {
      if (node.parentId) {
        const p = map.get(String(node.parentId));
        if (p) p.children.push(node); else roots.push(node);
      } else roots.push(node);
    });
    return roots;
  }

  onOrgChange() {
    // No-op: designations are now independent of department selection
  }

  // ── Load ──────────────────────────────────────────────────────────────────
  loadJobs() {
    this.loading = true;
    // Fetch a large batch in one shot — pagination is handled client-side.
    const params: any = {
      maxResultCount: 500,
      skipCount: 0,
    };
    if (this.searchText)           params.filter = this.searchText;
    if (this.filterStatus)         params.status = this.filterStatus;
    if (this.filterEmploymentType) params.employmentType = this.filterEmploymentType;

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/recruitment/job-openings', params }).subscribe({
      next: r => {
        this.jobs = r.items || [];
        this.page = 0;
        this.loading = false;
      },
      error: () => { this.loading = false; this.showToast('error', 'Failed to load job openings.'); }
    });
  }

  // ── Form ──────────────────────────────────────────────────────────────────
  openForm(job?: JobOpening) {
    this.editingId = job?.id ?? null;
    if (job) {
      this.form = {
        ...job,
        closingDate: job.closingDate ? job.closingDate.split('T')[0] : '',
      };
    } else {
      this.form = this.emptyForm();
    }
    this.formError = '';
    this.fieldErrors = {};
    this.showForm = true;
  }

  closeForm() { this.showForm = false; this.formError = ''; this.fieldErrors = {}; }

  // ── Validation helpers ────────────────────────────────────────────────────
  private isBlank(value: any): boolean {
    return value === null || value === undefined || String(value).trim().length === 0;
  }

  /** Validates a single field and stores/clears its error in fieldErrors. Returns true if valid. */
  validateField(name: string): boolean {
    const f = this.form;
    let error = '';

    switch (name) {
      case 'title': {
        const v = (f.title ?? '').trim();
        if (this.isBlank(f.title)) error = 'Job title is required.';
        else if (v.length < 3) error = 'Job title must be at least 3 characters.';
        else if (!this.TITLE_REGEX.test(v)) error = 'Only letters, numbers and & ( ) / , . \' + - are allowed.';
        break;
      }
      case 'jobCode': {
        const v = (f.jobCode ?? '').trim();
        if (this.isBlank(f.jobCode)) error = 'Job code is required.';
        else if (!this.JOB_CODE_REGEX.test(v)) error = 'Use letters/numbers only, e.g. JOB-001 (3-20 characters, single - or _ between segments).';
        break;
      }
      case 'departmentId':
        if (this.isBlank(f.departmentId)) error = 'Please select a department.';
        break;
      case 'designationId':
        if (this.isBlank(f.designationId)) error = 'Please select a designation.';
        break;
      case 'vacancyCount': {
        const v = String(f.vacancyCount ?? '').trim();
        if (this.isBlank(f.vacancyCount)) error = 'Number of vacancies is required.';
        else if (!this.INTEGER_REGEX.test(v)) error = 'Vacancies must be a whole number.';
        else if (Number(v) < 1 || Number(v) > 999) error = 'Vacancies must be between 1 and 999.';
        break;
      }
      case 'minExperienceYears': {
        const v = String(f.minExperienceYears ?? '').trim();
        if (v !== '' && !this.INTEGER_REGEX.test(v)) error = 'Min experience must be a whole number.';
        else if (v !== '' && Number(v) > 50) error = 'Min experience seems too high (max 50 years).';
        else if (!this.isBlank(f.maxExperienceYears) && Number(f.minExperienceYears || 0) > Number(f.maxExperienceYears)) {
          error = 'Min experience cannot exceed max experience.';
        }
        break;
      }
      case 'maxExperienceYears': {
        const v = String(f.maxExperienceYears ?? '').trim();
        if (v !== '' && !this.INTEGER_REGEX.test(v)) error = 'Max experience must be a whole number.';
        else if (v !== '' && Number(v) > 50) error = 'Max experience seems too high (max 50 years).';
        else if (!this.isBlank(f.minExperienceYears) && Number(f.maxExperienceYears || 0) < Number(f.minExperienceYears)) {
          error = 'Max experience cannot be less than min experience.';
        }
        break;
      }
      case 'minSalary': {
        const v = String(f.minSalary ?? '').trim();
        if (v !== '' && !this.MONEY_REGEX.test(v)) error = 'Enter a valid amount (numbers only, e.g. 25000).';
        else if (!this.isBlank(f.maxSalary) && Number(f.minSalary || 0) > Number(f.maxSalary)) {
          error = 'Min salary cannot exceed max salary.';
        }
        break;
      }
      case 'maxSalary': {
        const v = String(f.maxSalary ?? '').trim();
        if (v !== '' && !this.MONEY_REGEX.test(v)) error = 'Enter a valid amount (numbers only, e.g. 60000).';
        else if (!this.isBlank(f.minSalary) && Number(f.maxSalary || 0) < Number(f.minSalary)) {
          error = 'Max salary cannot be less than min salary.';
        }
        break;
      }
      case 'closingDate': {
        if (f.closingDate) {
          const picked = new Date(f.closingDate + 'T00:00:00');
          const today = new Date();
          today.setHours(0, 0, 0, 0);
          if (isNaN(picked.getTime())) error = 'Enter a valid date.';
          else if (picked < today) error = 'Closing date cannot be in the past.';
        }
        break;
      }
      case 'description': {
        if (!this.isBlank(f.description) && !this.FREE_TEXT_REGEX.test((f.description ?? '').trim())) {
          error = 'Description must be at least 10 meaningful characters (not just spaces or symbols).';
        }
        break;
      }
      case 'requirements': {
        if (!this.isBlank(f.requirements) && !this.FREE_TEXT_REGEX.test((f.requirements ?? '').trim())) {
          error = 'Requirements must be at least 10 meaningful characters (not just spaces or symbols).';
        }
        break;
      }
    }

    if (error) this.fieldErrors[name] = error;
    else delete this.fieldErrors[name];

    return !error;
  }

  /** Validates the whole form, populates fieldErrors, returns true if the form is valid. */
  validateForm(): boolean {
    const fields = [
      'title', 'jobCode', 'departmentId', 'designationId',
      'vacancyCount', 'minExperienceYears', 'maxExperienceYears',
      'minSalary', 'maxSalary', 'closingDate', 'description', 'requirements',
    ];
    // Trim whitespace-only text fields up front so "   " can't slip through as valid
    ['title', 'jobCode', 'description', 'requirements'].forEach(k => {
      if (typeof this.form[k] === 'string') this.form[k] = this.form[k].replace(/\s+/g, ' ');
    });

    let allValid = true;
    fields.forEach(f => { if (!this.validateField(f)) allValid = false; });
    return allValid;
  }

  hasError(name: string): boolean { return !!this.fieldErrors[name]; }

  saveJob() {
    if (!this.validateForm()) {
      this.formError = 'Please fix the highlighted fields before saving.';
      return;
    }
    this.formError = '';

    this.saving = true;
    const body = {
      ...this.form,
      title: (this.form.title ?? '').trim(),
      jobCode: (this.form.jobCode ?? '').trim().toUpperCase(),
      description: (this.form.description ?? '').trim(),
      requirements: (this.form.requirements ?? '').trim(),
      vacancyCount: Number(this.form.vacancyCount) || 1,
      minExperienceYears: Number(this.form.minExperienceYears) || 0,
      maxExperienceYears: Number(this.form.maxExperienceYears) || 0,
      minSalary: this.form.minSalary !== null && this.form.minSalary !== '' ? Number(this.form.minSalary) : null,
      maxSalary: this.form.maxSalary !== null && this.form.maxSalary !== '' ? Number(this.form.maxSalary) : null,
      closingDate: this.form.closingDate ? `${this.form.closingDate}T00:00:00` : null,
    };

    // FIXED URL: ABP puts the ID before the action name
    const url    = this.editingId ? `/api/app/recruitment/${this.editingId}/job-opening` : '/api/app/recruitment/job-opening';
    const method = this.editingId ? 'PUT' : 'POST';

    this.rest.request({ method, url, body }).subscribe({
      next: () => {
        this.saving = false;
        this.closeForm();
        this.showToast('success', `Job opening ${this.editingId ? 'updated' : 'created'} successfully.`);
        this.loadJobs();
      },
      error: (err: any) => {
        this.saving = false;
        this.formError = err?.error?.error?.message || 'Could not save job opening.';
      }
    });
  }

  // ── Status / Publish ──────────────────────────────────────────────────────
  togglePublish(job: JobOpening, event: Event) {
    event.stopPropagation();
    const prev = job.isPublished;
    job.isPublished = !job.isPublished;
    
    // FIXED URL & VERB: ABP defaults to POST for custom actions, and ID comes before action
    this.rest.request({ method: 'POST', url: `/api/app/recruitment/${job.id}/toggle-publish` }).subscribe({
      next: (r: any) => { job.isPublished = r.isPublished; this.showToast('success', `Job ${r.isPublished ? 'published' : 'unpublished'}.`); },
      error: () => { job.isPublished = prev; this.showToast('error', 'Could not update publish status.'); }
    });
  }

  onStatusChange(job: JobOpening, newStatus: string) {
    const prev = job.status;

    this.rest.request<any, any>({ method: 'PUT', url: `/api/app/recruitment/${job.id}/job-opening-status`, body: { status: newStatus } }).subscribe({
      next: (updated: any) => {
        // Confirm from server response so the model always reflects DB truth
        job.status = updated?.status ?? newStatus;
        this.showToast('success', `Status updated to ${job.status}.`);
      },
      error: (err: any) => {
        // Revert model — Angular will re-render the select to prev automatically
        job.status = prev;
        this.showToast('error', err?.error?.error?.message || 'Status update failed.');
      }
    });
  }

  // ── Delete ────────────────────────────────────────────────────────────────
  askDelete(job: JobOpening, event: Event) {
    event.stopPropagation();
    this.confirmDelete = job;
  }

  doDelete() {
    if (!this.confirmDelete) return;
    const id = this.confirmDelete.id;
    const name = this.confirmDelete.title;
    this.confirmDelete = null;

    // FIXED URL: ID comes before action name
    this.rest.request({ method: 'DELETE', url: `/api/app/recruitment/${id}/job-opening` }).subscribe({
      next: () => { this.showToast('success', `"${name}" deleted.`); this.loadJobs(); },
      error: () => this.showToast('error', 'Delete failed.')
    });
  }

  // ── Badges ────────────────────────────────────────────────────────────────
  statusBadge(s: string): string {
    return s === 'Open' ? 'badge-active' : s === 'Closed' ? 'badge-inactive' : 'badge-probation';
  }

  typePill(t: string): string {
    const m: any = {
      FullTime: 'bg-primary-subtle text-primary',
      PartTime: '',
      Contract: 'bg-warning-subtle text-warning',
      Intern: 'bg-success-subtle text-success',
    };
    return m[t] ?? 'bg-primary-subtle text-primary';
  }

  private emptyForm(): any {
    return {
      title: '', jobCode: '', departmentId: '', designationId: '',
      branchId: '', location: '', description: '', requirements: '',
      employmentType: 'FullTime', vacancyCount: 1,
      minExperienceYears: 0, maxExperienceYears: 0,
      minSalary: null, maxSalary: null,
      closingDate: '', status: 'Open', isPublished: false,
    };
  }
}