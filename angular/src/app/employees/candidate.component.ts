import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';

import { PersonalTabComponent }   from './tabs/personal-tab.component';
import { AddressTabComponent }    from './tabs/address-tab.component';
import { IdentityTabComponent }   from './tabs/identity-tab.component';
import { HiringTabComponent }     from './tabs/hiring-tab.component';
import { EducationTabComponent }  from './tabs/education-tab.component';
import { ExperienceTabComponent } from './tabs/experience-tab.component';
import { SkillsTabComponent }     from './tabs/skills-tab.component';
import { DocumentsTabComponent }  from './tabs/documents-tab.component';
import { ConfirmationService, Confirmation } from '@abp/ng.theme.shared';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

@Component({
  selector: 'app-candidate',
  standalone: true,
  imports: [
    CommonModule, FormsModule,
    PersonalTabComponent, AddressTabComponent, IdentityTabComponent,
    HiringTabComponent, EducationTabComponent, ExperienceTabComponent,
    SkillsTabComponent, DocumentsTabComponent,
    PaginationBarComponent,
  ],
  templateUrl: './candidate.component.html',
})
export class CandidateComponent implements OnInit {

  // ── List ───────────────────────────────────────────────────────────────────
  candidates: any[] = [];
  loading    = false;
  filter     = '';
  stageFilter = '';

  // ── Pagination ─────────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): any[] {
    return this.candidates.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  // ── Permissions ────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canActivateDeactivate = false;

  // ── Lookups ────────────────────────────────────────────────────────────────
  jobOpenings:         any[] = [];
  assignedClosedOpening: any = null;   // candidate's current opening if now Closed/OnHold
  organizations: any[] = [];
  branches:      any[] = [];
  shifts:        any[] = [];
  managers:      any[] = [];
  designations:  any[] = [];
  private orgRoleMap      = new Map<string, any[]>();
  private orgRolesLoading = new Set<string>();

  readonly documentTypes = [
    'Resume', 'Aadhaar', 'PAN', 'Passport', 'Driving License',
    'Offer Letter', 'Experience Letter', 'Other',
  ];

  readonly candidateStageOptions = [
    { value: 'Applied',            label: 'Applied' },
    { value: 'Shortlisted',        label: 'Shortlisted' },
    { value: 'InterviewScheduled', label: 'Interview Scheduled' },
    { value: 'InterviewDone',      label: 'Interview Done' },
    { value: 'Offered',            label: 'Offered' },
    { value: 'Hired',              label: 'Hired' },
    { value: 'Rejected',           label: 'Rejected' },
    { value: 'Withdrawn',          label: 'Withdrawn' },
  ];

  // ── Form state ─────────────────────────────────────────────────────────────
  showForm  = false;
  editingId: string | null = null;
  form: any = {};
  activeTab = 'personal';
  formError = '';
  saving    = false;
  submitted = false;
  fieldErrors: Record<string, string> = {};

  readonly todayDate = new Date().toISOString().split('T')[0];

  readonly candidateTabs = [
    { key: 'personal',   label: 'Personal' },
    { key: 'address',    label: 'Address' },
    { key: 'identity',   label: 'Identity' },
    { key: 'hiring',     label: 'Hiring' },
    { key: 'education',  label: 'Education' },
    { key: 'experience', label: 'Experience' },
    { key: 'skills',     label: 'Skills' },
    { key: 'documents',  label: 'Documents' },
  ];

  constructor(private rest: RestService, private permission: PermissionService, private confirmation: ConfirmationService ) {}

  ngOnInit(): void {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Recruitment.Candidates.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Recruitment.Candidates.Edit');
    this.canActivateDeactivate = this.permission.getGrantedPolicy('ArielHR.Recruitment.Candidates.Delete');
    this.loadLookups();
    this.loadCandidates();
  }

  // ── Lookups ────────────────────────────────────────────────────────────────

  loadLookups(): void {
    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/recruitment/job-openings',
      params: { maxResultCount: 200, status: 'Open' }  // only Open positions shown in dropdown
    }).subscribe({ next: r => this.jobOpenings = r?.items || [], error: () => {} });

    this.rest.request<any, any>({ method: 'GET', url: '/api/app/branch/lookup' })
      .subscribe(r => this.branches = r || []);
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/shift/lookup' })
      .subscribe(r => this.shifts = r || []);

    // Load active employees for the Reporting Manager dropdown
    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/employee',
      params: { isActive: true, maxResultCount: 500, isCandidate: false }
    }).subscribe({ next: r => this.managers = r?.items || [], error: () => {} });


    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/tree' }).subscribe({
      next: (tree: any[]) => { this.organizations = tree || []; },
      error: () => {
        this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/lookup' })
          .subscribe((flat: any[]) => { this.organizations = this.buildTreeFromFlat(flat || []); });
      },
    });
    // Designations are fully independent of departments — load all roles directly
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/designations' })
      .subscribe({ next: r => this.designations = r || [], error: () => {} });
  }

  private seedOrgRoleMapFromTree(nodes: any[]): void {
    nodes.forEach(n => {
      if (!this.orgRoleMap.has(String(n.id))) this.orgRoleMap.set(String(n.id), n.roles || []);
      if (n.children?.length) this.seedOrgRoleMapFromTree(n.children);
    });
  }

  private buildTreeFromFlat(flat: any[]): any[] {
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
    this.designations = result.sort((a, b) => (a.displayName || '').localeCompare(b.displayName || ''));
  }

  filteredOrgRoles = (orgId: any): any[] =>
    orgId ? (this.orgRoleMap.get(String(orgId)) || []) : [];

  onOrgChange(target: any): void {
    const orgId = target.departmentId;
    if (!orgId) return;
    const key = String(orgId);
    if (this.orgRolesLoading.has(key)) return;
    this.orgRolesLoading.add(key);
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/organization/${orgId}/roles` }).subscribe({
      next: (roles: any[]) => {
        this.orgRoleMap.set(key, roles || []);
        this.orgRolesLoading.delete(key);
        // Apply pre-filled designation from job opening if pending
        if (target._pendingDesignationId) {
          target.designationId = target._pendingDesignationId;
          delete target._pendingDesignationId;
        }
      },
      error: () => this.orgRolesLoading.delete(key),
    });
  }

  // ── List ───────────────────────────────────────────────────────────────────

  loadCandidates(): void {
    this.loading = true;
    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/employee',
      params: {
        isCandidate: true,
        filter: this.filter || undefined,
        interviewStage: this.stageFilter || undefined,
        maxResultCount: 1000,
      },
    }).subscribe({
      next: r => { this.candidates = r.items || []; this.loading = false; },
      error: () => { this.loading = false; },
    });
  }

  search(): void { this.page = 0; this.loadCandidates(); }

  stageLabel(v: string): string {
    return this.candidateStageOptions.find(s => s.value === v)?.label || v || '--';
  }

  trackById(_: number, item: any) { return item.id; }

  stageBadgeClass(stage: string): string {
    // Shortlisted has no Bootstrap subtle-color equivalent; styled via stageBadgeStyle() instead.
    if (stage === 'Shortlisted') return '';
    const map: Record<string, string> = {
      Applied:             'bg-info-subtle text-info',
      InterviewScheduled:  'bg-warning-subtle text-warning',
      InterviewDone:       'bg-warning-subtle text-warning',
      Offered:             'bg-info-subtle text-info',
      Hired:               'bg-success-subtle text-success',
      Rejected:            'bg-danger-subtle text-danger',
      Withdrawn:           'bg-secondary-subtle text-secondary',
    };
    return map[stage] || 'bg-secondary-subtle text-secondary';
  }

  stageBadgeStyle(stage: string): Record<string, string> {
    return stage === 'Shortlisted' ? { background: '#ede9fe', color: '#6d28d9' } : {};
  }

  // ── Form ───────────────────────────────────────────────────────────────────

  openCreate(): void {
    this.editingId = null;
    this.form      = this.emptyForm();
    this.formError = '';
    this.submitted = false;
    this.fieldErrors = {};
    this.activeTab = 'personal';
    this.showForm  = true;
    this.assignedClosedOpening = null;
  }

  openEdit(c: any): void {
    this.editingId = c.id;
    this.form = {
      ...this.emptyForm(), ...c,
      dateOfBirth:         this.toInputDate(c.dateOfBirth),
      passportExpiry:      this.toInputDate(c.passportExpiry),
      profileCreationDate: this.toInputDate(c.profileCreationDate) || this.today(),
      offerDate:           this.toInputDate(c.offerDate),
      expectedJoiningDate: this.toInputDate(c.expectedJoiningDate),
      emergencyPhone:      c.emergencyPhone || c.emergencyContactPhone || '',
      emergencyRelation:   c.emergencyRelation || c.emergencyContactRelation || '',
      educations: [], experiences: [],
      documents:  [this.emptyDocument()],
      createAsEmployee: false,
    };
    this.formError = '';
    this.submitted = false;
    this.fieldErrors = {};
    this.activeTab = 'personal';
    this.showForm  = true;
    this.loadSubRecords(c.id);

    // Always fetch the assigned opening by ID so we know its current status.
    // If it is no longer Open, pass it to the hiring tab as a disabled pre-filled option.
    this.assignedClosedOpening = null;
    const assignedId = c.jobOpeningId;
    if (assignedId) {
      // NOTE: ABP route is /{id}/job-opening (ID comes before the entity name)
      this.rest.request<any, any>({ method: 'GET', url: `/api/app/recruitment/${assignedId}/job-opening` })
        .subscribe({
          next: (j: any) => {
            if (j && j.status !== 'Open') {
              // Opening is now Closed/OnHold — surface it as a read-only disabled option
              this.assignedClosedOpening = j;
            }
            // If status is Open it is already (or will be) in the jobOpenings list — nothing extra needed
          },
          error: () => {}
        });
    }
  }

  closeForm(): void {
    this.showForm    = false;
    this.formError   = '';
    this.submitted   = false;
    this.fieldErrors = {};
  }

  activeTabIndex(): number { return this.candidateTabs.findIndex(t => t.key === this.activeTab); }

  nextTab(): void {
    const i = this.activeTabIndex();
    if (i < this.candidateTabs.length - 1) this.activeTab = this.candidateTabs[i + 1].key;
  }

  tabHasError(tabKey: string): boolean {
    if (!this.submitted) return false;
    const map: Record<string, string[]> = {
      personal:   ['firstName', 'lastName', 'middleName', 'email', 'phone', 'alternatePhone', 'dateOfBirth', 'gender'],
      identity:   ['panNumber', 'aadharNumber', 'passportNumber', 'passportExpiry', 'drivingLicense'],
      address:    ['pinCode', 'city', 'state', 'country', 'permanentAddress', 'currentAddress', 'emergencyContactName', 'emergencyPhone'],
      hiring:     ['resumeUrl', 'totalExperienceYears', 'previousNoticePeriodDays', 'referralName',
                   'profileCreationDate', 'offerDate', 'expectedJoiningDate', 'employeeCode', 'dateOfJoining',
                   'employmentType', 'departmentId', 'designationId', 'branchId', 'shiftId'],
      education:  ['educations'],
      experience: ['experiences'],
    };
    return (map[tabKey] || []).some(f => !!this.fieldErrors[f]);
  }

  saveCandidate(): void {
    this.submitted   = true;
    this.fieldErrors = this.runValidation(this.form);
    const errorMsg   = this.buildErrorSummary(this.fieldErrors);
    if (errorMsg) {
      this.formError = errorMsg;
      const t = this.candidateTabs.find(tab => this.tabHasError(tab.key));
      if (t) this.activeTab = t.key;
      return;
    }

    this.formError = '';
    this.saving    = true;
    const isCandidate = !this.form.createAsEmployee;
    const body        = this.buildPayload(isCandidate);

    const req = this.editingId
      ? this.rest.request<any, any>({ method: 'PUT',  url: `/api/app/employee/${this.editingId}`, body })
      : this.rest.request<any, any>({ method: 'POST', url: '/api/app/employee', body });

    req.subscribe({
      next: (saved: any) => {
        const savedId = saved?.id || this.editingId;
        Promise.all([
          this.saveEducationRecords(savedId),
          this.saveExperienceRecords(savedId),
          this.saveDocumentRecords(savedId),
        ]).then(() => {
          this.saving = false;
          this.closeForm();
          this.loadCandidates();
          // Refresh managers dropdown so newly created employees appear
          this.rest.request<any, any>({
            method: 'GET', url: '/api/app/employee',
            params: { isActive: true, maxResultCount: 500, isCandidate: false }
          }).subscribe({ next: r => this.managers = r?.items || [], error: () => {} });
        }).catch(err => {
          this.saving = false;
          this.formError = 'Saved but some sub-records failed: ' + (err?.message || '');
        });
      },
      error: err => { this.saving = false; this.formError = this.errorMessage(err, 'Could not save.'); },
    });
  }


  deleteCandidate(emp: any): void {
    this.confirmation.warn(
      `Deactivate ${emp.firstName} ${emp.lastName}?`,
      'Are you sure?'
    ).subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.rest.request({ method: 'DELETE', url: `/api/app/employee/${emp.id}` })
          .subscribe(() => this.loadCandidates());
      }
    });
  }

  reactivateCandidate(emp: any): void {
    this.confirmation.success(
      `Reactivate ${emp.firstName} ${emp.lastName} and restore their access?`,
      'Reactivate Candidate'
    ).subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.rest.request({
          method: 'PUT',
          url: `/api/app/employee/${emp.id}/reactivate`,
          body: {}
        }).subscribe({
          next: () => this.loadCandidates(),
          error: (err: any) => alert(this.errorMessage(err, 'Could not reactivate candidate.')),
        });
      }
    });
  }
  // ── Sub-record loaders ─────────────────────────────────────────────────────

  private loadSubRecords(id: string): void {
    this.rest.request<any, any[]>({ method: 'GET', url: `/api/app/employee-education/by-employee/${id}` })
      .subscribe({
        next: items => {
          this.form.educations = (items || []).map((e: any) => ({
            id: e.id, institution: e.institution, degree: e.degree,
            fieldOfStudy: e.fieldOfStudy, fromYear: e.fromYear,
            toYear: e.toYear, grade: e.grade, description: e.description,
          }));
        },
        error: () => {},
      });

    this.rest.request<any, any[]>({ method: 'GET', url: `/api/app/employee-experience/by-employee/${id}` })
      .subscribe({
        next: items => {
          this.form.experiences = (items || []).map((e: any) => ({
            id: e.id, companyName: e.companyName, designation: e.designation,
            department: e.department, fromDate: this.toInputDate(e.fromDate),
            toDate: this.toInputDate(e.toDate), isCurrent: e.isCurrent,
            location: e.location, description: e.description, reasonForLeaving: e.reasonForLeaving,
          }));
        },
        error: () => {},
      });

    this.rest.request<any, any[]>({ method: 'GET', url: `/api/app/employee-document/by-employee/${id}` })
      .subscribe({
        next: items => {
          this.form.documents = (items || []).length
            ? items.map((d: any) => ({
                id: d.id, documentType: d.documentType,
                documentNumber: d.fileName || d.documentNumber || '',
                documentReference: d.filePath || d.documentReference || '',
                notes: d.notes || '',
                hasFile: !!d.hasFile,
                contentType: d.contentType || '',
                fileContentBase64: null,
              }))
            : [this.emptyDocument()];
        },
        error: () => { this.form.documents = [this.emptyDocument()]; },
      });
  }

  // ── Sub-record event handlers ─────────────────────────────────────────────

  onDeleteEducation(id: string): void {
    if (id) this.rest.request({ method: 'DELETE', url: `/api/app/employee-education/${id}` }).subscribe();
  }
  onDeleteExperience(id: string): void {
    if (id) this.rest.request({ method: 'DELETE', url: `/api/app/employee-experience/${id}` }).subscribe();
  }
  onDeleteDocument(id: string): void {
    if (id) this.rest.request({ method: 'DELETE', url: `/api/app/employee-document/${id}` }).subscribe();
  }

  // Opens the uploaded file in a new tab. Freshly-picked files (not yet saved) are previewed
  // straight from the in-memory base64; already-persisted files are fetched on demand so the
  // document list itself never has to carry file bytes.
  onViewDocumentFile(doc: any): void {
    if (doc.fileContentBase64) {
      this.openFileBlob(doc.fileContentBase64, doc.contentType);
      return;
    }
    if (!doc.id) return;
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/employee-document/${doc.id}/file-content` })
      .subscribe({
        next: (r: any) => this.openFileBlob(r.fileContentBase64, r.contentType),
        error: (err: any) => { this.formError = this.errorMessage(err, 'Could not load the file.'); }
      });
  }

  private openFileBlob(base64: string, contentType: string): void {
    const byteChars = atob(base64);
    const byteNumbers = new Array(byteChars.length);
    for (let i = 0; i < byteChars.length; i++) byteNumbers[i] = byteChars.charCodeAt(i);
    const blob = new Blob([new Uint8Array(byteNumbers)], { type: contentType || 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    window.open(url, '_blank');
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  }

  // ── Sub-record savers ─────────────────────────────────────────────────────

  private saveEducationRecords(employeeId: string): Promise<void> {
    const valid = (this.form.educations || []).filter((e: any) =>
      e.institution?.trim() && e.degree?.trim() && e.fieldOfStudy?.trim() && e.fromYear);
    return Promise.all(valid.map((e: any) => {
      const p = {
        employeeId, institution: e.institution, degree: e.degree,
        fieldOfStudy: e.fieldOfStudy, fromYear: Number(e.fromYear),
        toYear: e.toYear ? Number(e.toYear) : null, grade: e.grade || '', description: e.description || '',
      };
      return e.id
        ? this.rest.request({ method: 'PUT',  url: `/api/app/employee-education/${e.id}`, body: p }).toPromise()
        : this.rest.request({ method: 'POST', url:  '/api/app/employee-education', body: p }).toPromise();
    })).then(() => {});
  }

  private saveExperienceRecords(employeeId: string): Promise<void> {
    const valid = (this.form.experiences || []).filter((e: any) =>
      e.companyName?.trim() && e.designation?.trim() && e.fromDate);
    return Promise.all(valid.map((e: any) => {
      const p = {
        employeeId, companyName: e.companyName, designation: e.designation,
        department: e.department || '', fromDate: this.toApiDate(e.fromDate),
        toDate: e.isCurrent ? null : this.toApiDateOrNull(e.toDate),
        isCurrent: e.isCurrent, location: e.location || '',
        description: e.description || '', reasonForLeaving: e.reasonForLeaving || '',
      };
      return e.id
        ? this.rest.request({ method: 'PUT',  url: `/api/app/employee-experience/${e.id}`, body: p }).toPromise()
        : this.rest.request({ method: 'POST', url:  '/api/app/employee-experience', body: p }).toPromise();
    })).then(() => {});
  }

  private saveDocumentRecords(employeeId: string): Promise<void> {
    const valid = (this.form.documents || []).filter((d: any) => d.documentType?.trim());
    return Promise.all(valid.map((d: any) => {
      const p = {
        employeeId, documentType: d.documentType,
        fileName: d.documentNumber || d.fileName || '',
        filePath: d.documentReference || d.filePath || '',
        fileSizeBytes: 0, isVerified: false, expiryDate: null, notes: d.notes || '',
        // Only send file fields when the user picked a NEW file — leaving these null on update
        // preserves whatever file is already stored (see EmployeeDocumentAppService.ApplyUploadedFile).
        fileContentBase64: d.fileContentBase64 || null,
        contentType: d.fileContentBase64 ? d.contentType : null,
        removeFile: !!d.removeFile,
      };
      return d.id
        ? this.rest.request({ method: 'PUT',  url: `/api/app/employee-document/${d.id}`, body: p }).toPromise()
        : this.rest.request({ method: 'POST', url:  '/api/app/employee-document', body: p }).toPromise();
    })).then(() => {});
  }

  // ── Validation ─────────────────────────────────────────────────────────────

  private runValidation(f: any): Record<string, string> {
    const errors: Record<string, string> = {};
    const NAME   = /^[A-Za-z][A-Za-z .'-]{0,49}$/;
    const MOBILE = /^[6-9]\d{9}$/;
    const EMAIL  = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;

    // ── Personal ──────────────────────────────────────────────────────────
    if (!f.firstName?.trim())               errors['firstName'] = 'First name is required.';
    else if (!NAME.test(f.firstName.trim())) errors['firstName'] = 'Enter a valid first name (letters only).';
    if (!f.lastName?.trim())                errors['lastName'] = 'Last name is required.';
    else if (!NAME.test(f.lastName.trim())) errors['lastName'] = 'Enter a valid last name (letters only).';
    if (f.middleName && !NAME.test(f.middleName.trim()))
      errors['middleName'] = 'Enter a valid middle name (letters only).';

    if (!f.email?.trim())                   errors['email'] = 'Email is required.';
    else if (!EMAIL.test(f.email.trim()))   errors['email'] = 'Enter a valid email address.';

    if (f.phone) {
      if (!MOBILE.test(f.phone)) errors['phone'] = 'Enter a valid 10-digit mobile number (starts with 6-9).';
    }
    if (f.alternatePhone) {
      if (!MOBILE.test(f.alternatePhone))    errors['alternatePhone'] = 'Enter a valid 10-digit mobile number (starts with 6-9).';
      else if (f.alternatePhone === f.phone) errors['alternatePhone'] = 'Alternate phone cannot be the same as the mobile number.';
    }

    // ── Address / Emergency Contact ──────────────────────────────────────────
    if (f.pinCode && !/^[1-9][0-9]{5}$/.test(f.pinCode))
      errors['pinCode'] = 'Enter a valid 6-digit PIN code.';
    if (f.city && !/^[A-Za-z .'-]{2,100}$/.test(f.city.trim()))
      errors['city'] = 'Enter a valid city name.';
    if (f.state && !/^[A-Za-z .'-]{2,100}$/.test(f.state.trim()))
      errors['state'] = 'Enter a valid state name.';
    if (f.country && !/^[A-Za-z .'-]{2,100}$/.test(f.country.trim()))
      errors['country'] = 'Enter a valid country name.';
    if (f.permanentAddress && !f.permanentAddress.trim())
      errors['permanentAddress'] = 'Address cannot contain only spaces.';
    if (f.currentAddress && !f.currentAddress.trim())
      errors['currentAddress'] = 'Address cannot contain only spaces.';
    if (f.emergencyContactName && !NAME.test(f.emergencyContactName.trim()))
      errors['emergencyContactName'] = 'Enter a valid name (letters only).';
    if (f.emergencyPhone) {
      if (!MOBILE.test(f.emergencyPhone))            errors['emergencyPhone'] = 'Enter a valid 10-digit mobile number (starts with 6-9).';
      else if (f.emergencyPhone === f.phone)         errors['emergencyPhone'] = 'Emergency contact number cannot be the same as the mobile number.';
      else if (f.alternatePhone && f.emergencyPhone === f.alternatePhone)
                                                      errors['emergencyPhone'] = 'Emergency contact number cannot be the same as the alternate phone.';
    }

    // ── Identity ──────────────────────────────────────────────────────────
    if (f.panNumber && !/^[A-Z]{5}[0-9]{4}[A-Z]$/.test(f.panNumber.toUpperCase()))
      errors['panNumber'] = 'Enter a valid PAN (e.g. ABCDE1234F).';
    if (f.aadharNumber && !/^[2-9]\d{11}$/.test(f.aadharNumber))
      errors['aadharNumber'] = 'Enter a valid 12-digit Aadhaar number.';
    if (f.passportNumber && !/^[A-Z][0-9]{7}$/.test(f.passportNumber.toUpperCase()))
      errors['passportNumber'] = 'Enter a valid passport number (e.g. A1234567).';
    if (f.passportExpiry) {
      const exp = new Date(f.passportExpiry);
      const today = new Date(); today.setHours(0, 0, 0, 0);
      if (exp <= today) errors['passportExpiry'] = 'Passport expiry date must be in the future.';
    }
    if (f.drivingLicense && !/^[A-Z0-9\-]{8,20}$/.test(f.drivingLicense.toUpperCase()))
      errors['drivingLicense'] = 'Enter a valid driving license number.';

    // ── Hiring ────────────────────────────────────────────────────────────
    if (f.totalExperienceYears !== null && f.totalExperienceYears !== '' &&
        (Number(f.totalExperienceYears) < 0 || Number(f.totalExperienceYears) > 50))
      errors['totalExperienceYears'] = 'Experience must be between 0 and 50 years.';
    if (f.previousNoticePeriodDays !== null && f.previousNoticePeriodDays !== '' &&
        (Number(f.previousNoticePeriodDays) < 0 || Number(f.previousNoticePeriodDays) > 365))
      errors['previousNoticePeriodDays'] = 'Notice period must be between 0 and 365 days.';
    if (f.resumeUrl && !/^https?:\/\/[^\s]+\.[^\s]{2,}$/i.test(f.resumeUrl))
      errors['resumeUrl'] = 'Enter a valid URL starting with http(s):// (e.g. https://drive.google.com/...).';
    if (f.source === 'Referral' && !f.referralName?.trim())
      errors['referralName'] = 'Referrer name is required when source is Referral.';
    if (f.profileCreationDate) {
      const applied = new Date(f.profileCreationDate);
      const today = new Date(); today.setHours(0, 0, 0, 0);
      if (applied > today) errors['profileCreationDate'] = 'Application date cannot be in the future.';
    }
    if (f.offerDate && f.expectedJoiningDate && new Date(f.expectedJoiningDate) < new Date(f.offerDate))
      errors['expectedJoiningDate'] = 'Expected joining date cannot be before the offer date.';

    const offeredStages = ['Offered', 'Joined', 'Onboarded'];
    if (offeredStages.includes(f.interviewStage) && !f.expectedJoiningDate)
      errors['expectedJoiningDate'] = 'Expected joining date is required.';

    if (f.createAsEmployee) {
      if (!f.employeeCode?.trim())           errors['employeeCode']  = 'Employee code is required.';
      else if (!/^[A-Za-z0-9][A-Za-z0-9\-\/]{1,29}$/.test(f.employeeCode.trim()))
                                              errors['employeeCode']  = 'Employee code must be alphanumeric (dashes/slashes allowed), 2-30 characters.';
      if (!f.dateOfJoining)                  errors['dateOfJoining'] = 'Date of joining is required.';
      else if (f.dateOfBirth && new Date(f.dateOfJoining) <= new Date(f.dateOfBirth))
                                              errors['dateOfJoining'] = 'Date of joining cannot be before or on the date of birth.';
      if (!f.employmentType)                 errors['employmentType'] = 'Employment type is required.';
      if (!f.departmentId)                   errors['departmentId']  = 'Organisation is required.';
      if (!f.designationId)                  errors['designationId'] = 'Designation is required.';
      if (!f.branchId)                       errors['branchId']      = 'Branch is required.';
      if (!f.shiftId)                        errors['shiftId']       = 'Shift is required.';
    }

    // ── Education / Experience (repeating rows) ──────────────────────────
    const eduErr = this.validateEducationRows(f.educations || []);
    if (eduErr) errors['educations'] = eduErr;
    const expErr = this.validateExperienceRows(f.experiences || []);
    if (expErr) errors['experiences'] = expErr;

    return errors;
  }

  private validateEducationRows(rows: any[]): string {
    const currentYear = new Date().getFullYear();
    for (const e of rows) {
      if (!e.institution && !e.degree && !e.fieldOfStudy && !e.fromYear) continue;
      if (!e.institution?.trim() || !e.degree?.trim() || !e.fieldOfStudy?.trim() || !e.fromYear)
        return 'Each education entry needs Institution, Degree, Field of Study, and From Year.';
      if (e.toYear && Number(e.toYear) < Number(e.fromYear))
        return 'Education "To Year" cannot be before "From Year".';
      if (Number(e.fromYear) > currentYear || (e.toYear && Number(e.toYear) > currentYear))
        return 'Education years cannot be in the future.';
    }
    return '';
  }

  private validateExperienceRows(rows: any[]): string {
    if (rows.filter(e => e.isCurrent).length > 1)
      return 'Only one experience entry can be marked "Currently Working Here".';
    for (const e of rows) {
      if (!e.companyName && !e.designation && !e.fromDate) continue;
      if (!e.companyName?.trim() || !e.designation?.trim() || !e.fromDate)
        return 'Each experience entry needs Company Name, Designation, and From Date.';
      if (!e.isCurrent && e.toDate && new Date(e.toDate) < new Date(e.fromDate))
        return 'Experience "To Date" cannot be before "From Date".';
    }
    return '';
  }

  private buildErrorSummary(errors: Record<string, string>): string {
    const msgs = Object.values(errors).filter(Boolean);
    if (!msgs.length) return '';
    return msgs.length === 1 ? msgs[0] : `Please fix ${msgs.length} validation errors before saving.`;
  }

  // ── Payload builder ────────────────────────────────────────────────────────

  private buildPayload(isCandidate: boolean): any {
    const f = this.form;
    return {
      isCandidate,
      firstName:    f.firstName,
      middleName:   f.middleName || '',
      lastName:     f.lastName,
      email:        f.email,
      phone:        f.phone || '',
      alternatePhone: f.alternatePhone || '',
      dateOfBirth:  this.toApiDateOrNull(f.dateOfBirth),
      gender:       f.gender || '',
      maritalStatus: f.maritalStatus || '',
      bloodGroup:   f.bloodGroup || '',
      nationality:  f.nationality || 'Indian',
      currentAddress:   f.currentAddress || '',
      permanentAddress: f.permanentAddress || '',
      city: f.city || '', state: f.state || '', pinCode: f.pinCode || '', country: f.country || 'India',
      panNumber:      f.panNumber || '',
      aadharNumber:   f.aadharNumber || '',
      passportNumber: f.passportNumber || '',
      passportExpiry: this.toApiDateOrNull(f.passportExpiry),
      drivingLicense: f.drivingLicense || '',
      emergencyContactName:  f.emergencyContactName || '',
      emergencyRelation:     f.emergencyRelation || '',
      emergencyContactPhone: f.emergencyPhone || f.emergencyContactPhone || '',
      interviewStage:     f.interviewStage || 'Applied',
      source:             f.source || '',
      referralName:       f.referralName || '',
      profileCreationDate: this.toApiDateOrNull(f.profileCreationDate),
      resumeUrl:          f.resumeUrl || '',
      linkedInUrl:        f.linkedInUrl || '',
      portfolio:          f.portfolio || '',
      currentCompany:     f.currentCompany || '',
      totalExperienceYears: this.toNumberOrNull(f.totalExperienceYears),
      previousNoticePeriodDays: this.toNumberOrNull(f.previousNoticePeriodDays),
      currentCtc:    this.toNumberOrNull(f.currentCtc),
      expectedCtc:   this.toNumberOrNull(f.expectedCtc),
      offeredCtc:    this.toNumberOrNull(f.offeredCtc),
      offerDate:     this.toApiDateOrNull(f.offerDate),
      expectedJoiningDate: this.toApiDateOrNull(f.expectedJoiningDate),
      interviewNotes:  f.interviewNotes || '',
      rejectionReason: f.rejectionReason || '',
      jobOpeningId:    f.jobOpeningId || null,
      skills:          f.skills || '',
      primarySkill:    f.primarySkill || '',
      primarySkillYears: this.toNumberOrNull(f.primarySkillYears),
      languages:       f.languages || '',
      // Employment fields — only sent when converting to employee
      ...(isCandidate ? {} : {
        employeeCode:   f.employeeCode,
        dateOfJoining:  this.toApiDate(f.dateOfJoining),
        employmentType: f.employmentType,
        organizationId: f.departmentId,
        designationId:  f.designationId,
        branchId:            f.branchId,
        shiftId:             f.shiftId,
        reportingManagerId:  f.reportingManagerId || null,
        initialPassword:     f.initialPassword || null,
      }),
    };
  }

  // ── Helpers ────────────────────────────────────────────────────────────────

  private emptyForm(): any {
    return {
      isCandidate: true, createAsEmployee: false,
      firstName: '', middleName: '', lastName: '', email: '', phone: '', alternatePhone: '',
      dateOfBirth: '', gender: '', maritalStatus: 'Single', nationality: 'Indian', bloodGroup: '',
      linkedInUrl: '', portfolio: '',
      currentAddress: '', permanentAddress: '', city: '', state: '', pinCode: '', country: 'India',
      panNumber: '', aadharNumber: '', passportNumber: '', passportExpiry: '', drivingLicense: '',
      emergencyContactName: '', emergencyRelation: '', emergencyPhone: '',
      source: 'LinkedIn', referralName: '',
      profileCreationDate: this.today(),
      interviewStage: 'Applied',
      jobOpeningId: '',
      currentCompany: '', totalExperienceYears: null, previousNoticePeriodDays: null,
      currentCtc: null, expectedCtc: null, offeredCtc: null,
      offerDate: '', expectedJoiningDate: '',
      resumeUrl: '', interviewNotes: '', rejectionReason: '',
      skills: '', primarySkill: '', primarySkillYears: null, languages: '',
      // Convert-to-employee fields
      employeeCode: '', dateOfJoining: '', employmentType: 'FullTime',
      departmentId: '', designationId: '', branchId: '', shiftId: '', reportingManagerId: '', initialPassword: '',
      educations: [], experiences: [],
      documents: [this.emptyDocument()],
    };
  }

  private emptyDocument(): any {
    return { documentType: '', documentNumber: '', documentReference: '', notes: '', hasFile: false, contentType: '', fileContentBase64: null };
  }

  private today(): string { return new Date().toISOString().split('T')[0]; }

  private toInputDate(v: any): string {
    if (!v) return '';
    return typeof v === 'string' ? v.split('T')[0] : new Date(v).toISOString().split('T')[0];
  }

  private toApiDate(v: any): string { return `${this.toInputDate(v)}T00:00:00`; }
  private toApiDateOrNull(v: any): string | null { return v ? this.toApiDate(v) : null; }

  private toNumberOrNull(v: any): number | null { return v !== null && v !== undefined && v !== '' ? Number(v) : null; }

  private errorMessage(err: any, fallback: string): string {
    return err?.error?.error?.message || err?.error?.message || err?.message || fallback;
  }

}