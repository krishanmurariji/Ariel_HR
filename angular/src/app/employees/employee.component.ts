import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';

import { PersonalTabComponent }     from './tabs/personal-tab.component';
import { AddressTabComponent }      from './tabs/address-tab.component';
import { IdentityTabComponent }     from './tabs/identity-tab.component';
import { EmploymentTabComponent }   from './tabs/employment-tab.component';
import { ProbationTabComponent }    from './tabs/probation-tab.component';
import { CompensationTabComponent } from './tabs/compensation-tab.component';
import { BankTabComponent }         from './tabs/bank-tab.component';
import { EducationTabComponent }    from './tabs/education-tab.component';
import { ExperienceTabComponent }   from './tabs/experience-tab.component';
import { SkillsTabComponent }       from './tabs/skills-tab.component';
import { AssetsTabComponent }       from './tabs/assets-tab.component';
import { DocumentsTabComponent }    from './tabs/documents-tab.component';
import { ConfirmationService, Confirmation } from '@abp/ng.theme.shared';

@Component({
  selector: 'app-employee',
  standalone: true,
  imports: [
    CommonModule, FormsModule,
    PersonalTabComponent, AddressTabComponent, IdentityTabComponent,
    EmploymentTabComponent, ProbationTabComponent, CompensationTabComponent,
    BankTabComponent, EducationTabComponent, ExperienceTabComponent,
    SkillsTabComponent, AssetsTabComponent, DocumentsTabComponent,
  ],
  templateUrl: './employee.component.html',
  // styleUrl: '../shared/components/hr-shared.component.scss',
})
export class EmployeeComponent implements OnInit {

  // ── List data ──────────────────────────────────────────────────────────────
  employees: any[] = [];
  loading = false;
  filter = '';
  statusFilter = '';
  deptFilter = '';

  // ── Permissions ────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canActivateDeactivate = false;
  canManageAssets = false;

  // ── Lookups ────────────────────────────────────────────────────────────────
  branches: any[]         = [];
  shifts: any[]           = [];
  organizations: any[]    = [];
  managers: any[]         = [];
  salaryStructures: any[] = [];
  designations: any[]      = [];
  private orgRoleMap   = new Map<string, any[]>();

  // ── Document types ─────────────────────────────────────────────────────────
  readonly documentTypes = [
    'Resume', 'Aadhaar', 'PAN', 'Passport', 'Driving License',
    'Offer Letter', 'Experience Letter', 'Other'
  ];

  // ── Employee form state ────────────────────────────────────────────────────
  showForm      = false;
  editingId: string | null = null;
  form: any     = {};
  activeTab     = 'personal';
  formError     = '';
  savingEmployee = false;
  submitted     = false;
  empFieldErrors: Record<string, string> = {};
  sendReinvite  = false;

  // ── Assets assign panel ────────────────────────────────────────────────────
  showAssignPanel = false;
  assignPanel: any = {};

  // ── Status action modal ────────────────────────────────────────────────────
  showStatusModal = false;
  statusTarget: any  = null;
  statusForm: any    = {};
  statusError        = '';
  statusSaving       = false;

  readonly todayDate = new Date().toISOString().split('T')[0];

  readonly empTabs = [
    { key: 'personal',     label: 'Personal' },
    { key: 'address',      label: 'Address' },
    { key: 'identity',     label: 'Identity' },
    { key: 'hiring',       label: 'Employment' },
    { key: 'education',    label: 'Education' },
    { key: 'experience',   label: 'Experience' },
    { key: 'skills',       label: 'Skills' },
    { key: 'documents',    label: 'Documents' },
    { key: 'probation',    label: 'Probation' },
    { key: 'bank',         label: 'Statutory' },
    { key: 'compensation', label: 'Salary' },
    { key: 'assets',       label: 'Assets' },
  ];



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

  get filteredManagers(): any[] {
    return this.editingId
      ? this.managers.filter(m => m.id !== this.editingId)
      : this.managers;
  }

  constructor(
    private rest: RestService,
    private permission: PermissionService,
    private confirmation: ConfirmationService,
  ) {}

  ngOnInit(): void {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Recruitment.Employees.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Recruitment.Employees.Edit');
    this.canActivateDeactivate = this.permission.getGrantedPolicy('ArielHR.Recruitment.Employees.ActivateDeactivate');
    this.canManageAssets = this.canEdit || this.permission.getGrantedPolicy('ArielHR.Setup.Assets.Edit');
    this.loadLookups();
    this.loadEmployees();
  }

  // ── Lookups ────────────────────────────────────────────────────────────────

  loadLookups(): void {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/branch/lookup' })
      .subscribe(r => this.branches = r || []);
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/shift/lookup' })
      .subscribe(r => this.shifts = r || []);
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/salary-structures' })
      .subscribe({ next: r => this.salaryStructures = r || [], error: () => {} });

    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/employee',
      params: { isActive: true, maxResultCount: 500, isCandidate: false }
    }).subscribe({ next: r => this.managers = r?.items || [], error: () => {} });
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/tree' }).subscribe({
      next: (tree: any[]) => { this.organizations = tree || []; },
      error: () => {
        this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/lookup' })
          .subscribe((flat: any[]) => { this.organizations = this.buildTreeFromFlat(flat || []); });
      }
    });
    // Designations are fully independent of departments — load all roles directly
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/organization/designations' })
      .subscribe({ next: r => this.designations = r || [], error: () => {} });
  }

  private seedOrgRoleMapFromTree(nodes: any[]): void {
    nodes.forEach(node => {
      if (!this.orgRoleMap.has(String(node.id)))
        this.orgRoleMap.set(String(node.id), node.roles || []);
      if (node.children?.length) this.seedOrgRoleMapFromTree(node.children);
    });
  }

  private buildTreeFromFlat(flat: any[]): any[] {
    const map = new Map<string, any>();
    flat.forEach(o => map.set(String(o.id), { ...o, children: [], roles: o.roles || [] }));
    const roots: any[] = [];
    map.forEach(node => {
      if (node.parentId) {
        const parent = map.get(String(node.parentId));
        if (parent) parent.children.push(node); else roots.push(node);
      } else roots.push(node);
    });
    return roots;
  }

  filteredOrgRoles = (orgId: any): any[] => {
    if (!orgId) return [];
    return this.orgRoleMap.get(String(orgId)) || [];
  };

  // ── Employee list ──────────────────────────────────────────────────────────

  loadEmployees(): void {
    this.loading = true;
    this.rest.request<any, any>({
      method: 'GET', url: '/api/app/employee',
      params: {
        isCandidate: false,
        filter: this.filter || undefined,
        organizationId: this.deptFilter || undefined,
        status: this.statusFilter || undefined,
        maxResultCount: 1000,
      }
    }).subscribe({
      next: r => {
        const items: any[] = r.items || [];
        this.employees = items.map(emp => ({
          ...emp,
          organizationName: emp.organizationName || this.resolveOrgName(emp.organizationId || emp.departmentId),
          designationName:  emp.designationName  || this.resolveRoleName(emp.organizationId || emp.departmentId, emp.designationId),
        }));
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  private resolveOrgName(orgId: any): string {
    if (!orgId) return '';
    const search = (nodes: any[]): string => {
      for (const n of nodes) {
        if (String(n.id) === String(orgId)) return n.displayName || '';
        if (n.children?.length) { const found = search(n.children); if (found) return found; }
      }
      return '';
    };
    return search(this.organizations);
  }

  private resolveRoleName(orgId: any, roleId: any): string {
    if (!orgId || !roleId) return '';
    const roles: any[] = this.orgRoleMap.get(String(orgId)) || [];
    return roles.find((r: any) => String(r.id) === String(roleId))?.displayName || '';
  }

  search(): void { this.loadEmployees(); }

  // ── Employee form ──────────────────────────────────────────────────────────

  openCreate(): void {
    this.editingId    = null;
    this.form         = this.emptyForm();
    this.formError    = '';
    this.submitted    = false;
    this.empFieldErrors = {};
    this.activeTab    = 'personal';
    this.showForm     = true;
  }

  openEdit(emp: any): void {
    this.editingId = emp.id;
    this.form = {
      ...this.emptyForm(), ...emp,
      
      // Safely map organization
      departmentId: emp.organizationId || emp.departmentId || '',
      
      // DATES: Map exactly as expected by the date inputs
      expectedJoiningDate: this.toInputDate(emp.expectedJoiningDate || emp.dateOfJoining),
      dateOfBirth:         this.toInputDate(emp.dateOfBirth),
      dateOfJoining:       this.toInputDate(emp.dateOfJoining),
      passportExpiry:      this.toInputDate(emp.passportExpiry),
      
      // EMERGENCY CONTACT: Populate both naming variations to guarantee the HTML template catches it
      emergencyPhone:           emp.emergencyContactPhone || emp.emergencyPhone || '',
      emergencyContactPhone:    emp.emergencyContactPhone || emp.emergencyPhone || '', // HTML safety net
      emergencyRelation:        emp.emergencyRelation || emp.emergencyContactRelation || '',
      emergencyContactRelation: emp.emergencyRelation || emp.emergencyContactRelation || '', // HTML safety net
      
      educations: [], experiences: [], assets: [],
      documents: [this.emptyDocument()],
    };
    
    this.formError    = '';
    this.submitted    = false;
    this.empFieldErrors = {};
    this.activeTab    = 'personal';
    this.showForm     = true;

    this.loadEmpEducations(emp.id);
    this.loadEmpExperiences(emp.id);
    this.loadEmpDocuments(emp.id);
    this.loadEmpAssets(emp.id);
  }

  private buildEmployeePayload(source: any): any {
    return {
      employeeCode: source.employeeCode,
      firstName: source.firstName, middleName: source.middleName || '', lastName: source.lastName,
      email: source.email, phone: source.phone, alternatePhone: source.alternatePhone || '',
      
      // Dates
      dateOfBirth: this.toApiDate(source.dateOfBirth), 
      dateOfJoining: this.toApiDate(source.dateOfJoining),
      // Fix: C# requires ExpectedJoiningDate, so we fall back to DateOfJoining if empty
      expectedJoiningDate: this.toApiDateOrNull(source.expectedJoiningDate || source.dateOfJoining), 
      
      gender: source.gender, maritalStatus: source.maritalStatus || '', bloodGroup: source.bloodGroup || '',
      
      // Employment Data
      employmentType: source.employmentType, 
      // Fix: Explicitly sending organizationId
      organizationId: source.departmentId || source.organizationId || null, 
      departmentId: source.departmentId || source.organizationId || null, 
      designationId: source.designationId || null,
      branchId: source.branchId || null,
      shiftId: source.shiftId || null,
      reportingManagerId: source.reportingManagerId || null,
      role: source.role || '',
      workEmail: source.workEmail || '', workLocationType: source.workLocationType || '',
      
      initialPassword: source.initialPassword || null,
      permanentAddress: source.permanentAddress || '', currentAddress: source.currentAddress || '',
      city: source.city || '', state: source.state || '', pinCode: source.pinCode || '',
      country: source.country || 'India',
      
      // Fix: Emergency Contact mapped exactly as C# expects
      emergencyContactName: source.emergencyContactName || '',
      emergencyRelation: source.emergencyRelation || source.emergencyContactRelation || '', 
      emergencyContactPhone: source.emergencyPhone || source.emergencyContactPhone || '',
      
      // IDs & Documents
      panNumber: source.panNumber || '', aadharNumber: source.aadharNumber || '',
      passportNumber: source.passportNumber || '',
      passportExpiry: this.toApiDateOrNull(source.passportExpiry),
      drivingLicense: source.drivingLicense || '',
      uanNumber: source.uanNumber || '', pfNumber: source.pfNumber || '',
      esicNumber: source.esicNumber || '',
      
      // Banking
      bankName: source.bankName || '', bankAccountNumber: source.bankAccountNumber || '',
      ifscCode: source.ifscCode || '', bankAccountHolder: source.bankAccountHolder || '',
      bankBranch: source.bankBranch || '', bankAccountType: source.bankAccountType || '',
      
      // Probation & Notice
      probationDuration: this.toNumberOrNull(source.probationDuration) || 0,
      probationUnit: source.probationUnit || 'months',
      confirmationStatus: source.confirmationStatus || '', probationNotes: source.probationNotes || '',
      noticePeriodDays: this.toNumberOrNull(source.noticePeriodDays) || 0,
      noticeBuyout: source.noticeBuyout || '', noticePreference: source.noticePreference || '',
      noticePeriodNotes: source.noticePeriodNotes || '', exitReason: source.exitReason || '',
      
      // Compensation & Skills
      salaryStructureId: source.salaryStructureId || null,
      skills: source.skills || '', primarySkill: source.primarySkill || '',
      primarySkillYears: this.toNumberOrNull(source.primarySkillYears),
      languages: source.languages || '',
    };
  }

  closeForm(): void {
    this.showForm     = false;
    this.formError    = '';
    this.submitted    = false;
    this.empFieldErrors = {};
    this.sendReinvite = false;
  }

  activeTabIndex(): number { return this.empTabs.findIndex(t => t.key === this.activeTab); }

  nextTab(): void {
    const i = this.activeTabIndex();
    if (i < this.empTabs.length - 1) this.activeTab = this.empTabs[i + 1].key;
  }

  empTabHasError(tabKey: string): boolean {
    if (!this.submitted) return false;
    const map: Record<string, string[]> = {
      personal:     ['firstName', 'lastName', 'middleName', 'email', 'phone', 'alternatePhone', 'dateOfBirth', 'gender'],
      address:      ['pinCode', 'city', 'state', 'country', 'permanentAddress', 'currentAddress', 'emergencyContactName', 'emergencyPhone'],
      identity:     ['panNumber', 'aadharNumber', 'passportNumber', 'passportExpiry', 'drivingLicense'],
      hiring:       ['employeeCode', 'dateOfJoining', 'employmentType', 'departmentId', 'designationId', 'branchId', 'shiftId', 'workEmail'],
      education:    ['educations'],
      experience:   ['experiences'],
      probation:    ['probationDuration', 'noticePeriodDays'],
      compensation: [],
      bank:         ['uanNumber', 'pfNumber', 'esicNumber', 'bankAccountNumber', 'ifscCode', 'bankAccountHolder'],
    };
    return (map[tabKey] || []).some(f => !!this.empFieldErrors[f]);
  }

  saveForm(): void {
    this.submitted      = true;
    this.empFieldErrors = this.runEmpValidation(this.form);
    const errorMsg      = this.buildErrorSummary(this.empFieldErrors);

    if (errorMsg) {
      this.formError = errorMsg;
      const firstErrorTab = this.empTabs.find(t => this.empTabHasError(t.key));
      if (firstErrorTab) this.activeTab = firstErrorTab.key;
      return;
    }

    this.formError     = '';
    this.savingEmployee = true;
    const body          = this.buildEmployeePayload(this.form);
    const req           = this.editingId
      ? this.rest.request({ method: 'PUT',  url: `/api/app/employee/${this.editingId}`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/employee', body });

    req.subscribe({
      next: (emp: any) => {
        const employeeId = emp?.id || this.editingId;
        Promise.all([
          this.saveEmpEducationRecords(employeeId),
          this.saveEmpExperienceRecords(employeeId),
          this.saveEmpDocumentRecords(employeeId),
        ]).then(() => {
          const reinvitePromise = (this.sendReinvite && this.editingId)
            ? this.rest.request({ method: 'POST', url: `/api/app/employee/${this.editingId}/send-reinvite`, body: {} }).toPromise().catch(() => {})
            : Promise.resolve();
          return reinvitePromise;
        }).then(() => {
          this.savingEmployee = false;
          this.closeForm();
          this.loadEmployees();
          // Refresh managers dropdown so newly created employee appears
          this.rest.request<any, any>({
            method: 'GET', url: '/api/app/employee',
            params: { isActive: true, maxResultCount: 500, isCandidate: false }
          }).subscribe({ next: r => this.managers = r?.items || [], error: () => {} });
        }).catch(err => {
          this.savingEmployee = false;
          this.formError = 'Employee saved but some records failed: ' + (err?.message || '');
        });
      },
      error: err => {
        this.savingEmployee = false;
        this.formError = this.errorMessage(err, 'Employee could not be saved.');
      }
    });
  }

  deleteEmployee(emp: any): void {
    this.confirmation.warn(
      `Are you sure you want to deactivate ${emp.firstName} ${emp.lastName}?`,
      'Deactivate Employee'
    ).subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.rest.request({ method: 'DELETE', url: `/api/app/employee/${emp.id}` })
          .subscribe(() => this.loadEmployees());
      }
    });
  }

  reactivateEmployee(emp: any): void {
    this.confirmation.success(
      `Reactivate ${emp.firstName} ${emp.lastName} and restore their access?`,
      'Reactivate Employee'
    ).subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.rest.request({
          method: 'PUT',
          url: `/api/app/employee/${emp.id}/reactivate`,
          body: {}
        }).subscribe({
          next: () => this.loadEmployees(),
          error: (err: any) => alert(this.errorMessage(err, 'Could not reactivate employee.')),
        });
      }
    });
  }

  // ── Education helpers ──────────────────────────────────────────────────────

  private loadEmpEducations(id: string): void {
    const mapItems = (items: any[]) => (items || []).map((e: any) => ({
      id: e.id, institution: e.institution, degree: e.degree, fieldOfStudy: e.fieldOfStudy,
      fromYear: e.fromYear, toYear: e.toYear, grade: e.grade, description: e.description,
    }));
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/employee-education/by-employee/${id}` })
      .subscribe({
        next: (items: any[]) => {
          if (items?.length) {
            this.form.educations = mapItems(items);
          }
        },
        error: () => {}
      });
  }

  onDeleteEmpEducation(id: string): void {
    if (id) this.rest.request({ method: 'DELETE', url: `/api/app/employee-education/${id}` }).subscribe();
  }

  private saveEmpEducationRecords(employeeId: string): Promise<void> {
    const edus: any[] = this.form.educations || [];
    const valid = edus.filter((e: any) => e.institution?.trim() && e.degree?.trim() && e.fieldOfStudy?.trim() && e.fromYear);
    const calls = valid.map((e: any) => {
      const payload = {
        employeeId, institution: e.institution, degree: e.degree, fieldOfStudy: e.fieldOfStudy,
        fromYear: Number(e.fromYear), toYear: e.toYear ? Number(e.toYear) : null,
        grade: e.grade || '', description: e.description || '',
      };
      if (e.id) return this.rest.request({ method: 'PUT',  url: `/api/app/employee-education/${e.id}`, body: payload }).toPromise();
      return      this.rest.request({ method: 'POST', url: '/api/app/employee-education', body: payload }).toPromise();
    });
    return Promise.all(calls).then(() => {});
  }

  // ── Experience helpers ─────────────────────────────────────────────────────

  private loadEmpExperiences(id: string): void {
    const mapItems = (items: any[]) => (items || []).map((e: any) => ({
      id: e.id, companyName: e.companyName, designation: e.designation,
      department: e.department, fromDate: this.toInputDate(e.fromDate),
      toDate: this.toInputDate(e.toDate), isCurrent: e.isCurrent,
      location: e.location, description: e.description, reasonForLeaving: e.reasonForLeaving,
    }));
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/employee-experience/by-employee/${id}` })
      .subscribe({
        next: (items: any[]) => {
          if (items?.length) {
            this.form.experiences = mapItems(items);
          }
        },
        error: () => {}
      });
  }

  onDeleteEmpExperience(id: string): void {
    if (id) this.rest.request({ method: 'DELETE', url: `/api/app/employee-experience/${id}` }).subscribe();
  }

  private saveEmpExperienceRecords(employeeId: string): Promise<void> {
    const exps: any[] = this.form.experiences || [];
    const valid = exps.filter((e: any) => e.companyName?.trim() && e.designation?.trim() && e.fromDate);
    const calls = valid.map((e: any) => {
      const payload = {
        employeeId, companyName: e.companyName, designation: e.designation,
        department: e.department || '', fromDate: this.toApiDate(e.fromDate),
        toDate: e.isCurrent ? null : this.toApiDateOrNull(e.toDate), isCurrent: e.isCurrent,
        location: e.location || '', description: e.description || '', reasonForLeaving: e.reasonForLeaving || '',
      };
      if (e.id) return this.rest.request({ method: 'PUT',  url: `/api/app/employee-experience/${e.id}`, body: payload }).toPromise();
      return      this.rest.request({ method: 'POST', url: '/api/app/employee-experience', body: payload }).toPromise();
    });
    return Promise.all(calls).then(() => {});
  }

  // ── Document helpers ───────────────────────────────────────────────────────

  private loadEmpDocuments(id: string): void {
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/employee-document/by-employee/${id}` })
      .subscribe({
        next: (items: any[]) => {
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
        error: () => { this.form.documents = [this.emptyDocument()]; }
      });
  }

  onDeleteEmpDocument(id: string): void {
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

  private saveEmpDocumentRecords(employeeId: string): Promise<void> {
    const docs: any[] = this.form.documents || [];
    const valid = docs.filter((d: any) => d.documentType?.trim());
    const calls = valid.map((d: any) => {
      const payload = {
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
      if (d.id) return this.rest.request({ method: 'PUT',  url: `/api/app/employee-document/${d.id}`, body: payload }).toPromise();
      return      this.rest.request({ method: 'POST', url: '/api/app/employee-document', body: payload }).toPromise();
    });
    return Promise.all(calls).then(() => {});
  }

  // ── Asset helpers ──────────────────────────────────────────────────────────

  private loadEmpAssets(employeeId: string): void {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/asset', params: { employeeId, maxResultCount: 100 } })
      .subscribe({
        next: (result: any) => {
          this.form.assets = (result?.items || []).map((a: any) => ({
            id: a.id, assetCode: a.assetCode || '', name: a.name || '',
            category: a.category || '', serialNumber: a.serialNumber || '',
            status: a.status || '', assignedDate: a.assignedDate, notes: a.notes || '',
          }));
        },
        error: () => { this.form.assets = []; }
      });
  }

  availableAssets: any[] = [];
  availableLoading = false;

  setActiveTab(key: string): void {
    this.activeTab = key;
    if (key === 'assets' && this.editingId) {
      this.loadAvailableAssets();
      this.loadEmpAssets(this.editingId); // Always refresh assigned assets when switching to tab
    }
  }

  onAssetChanged(): void {
    if (this.editingId) {
      this.loadEmpAssets(this.editingId);
      this.loadAvailableAssets();
    }
  }

  loadAvailableAssets(): void {
    this.availableLoading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/asset', params: { status: 'Available', maxResultCount: 200 } })
      .subscribe({
        next: (r: any) => { this.availableAssets = r?.items || []; this.availableLoading = false; },
        error: () => { this.availableLoading = false; }
      });
  }

  closeAssignPanel(): void {
    this.showAssignPanel = false;
    this.assignPanel = {};
    this.availableAssets = [];
  }

  lookupAssetByCode(): void {
    const code = (this.assignPanel.assetCode || '').trim();
    if (!code) return;
    this.assignPanel.lookupError  = '';
    this.assignPanel.foundAsset   = null;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/asset', params: { filter: code, maxResultCount: 10 } })
      .subscribe({
        next: (result: any) => {
          const items: any[] = result?.items || [];
          const exact = items.find((a: any) => (a.assetCode || '').toLowerCase() === code.toLowerCase());
          if (exact)              this.assignPanel.foundAsset   = exact;
          else if (items.length === 1) this.assignPanel.foundAsset = items[0];
          else if (items.length > 1)   this.assignPanel.lookupError = `${items.length} assets match "${code}". Use an exact Asset Code.`;
          else                         this.assignPanel.lookupError = `No asset found with code "${code}".`;
        },
        error: () => { this.assignPanel.lookupError = 'Lookup failed. Check the Asset Code and try again.'; }
      });
  }

  confirmAssignAsset(): void {
    if (!this.assignPanel.foundAsset || !this.editingId) return;
    this.assignPanel.saving = true;
    this.rest.request({
      method: 'POST', url: `/api/app/asset/${this.assignPanel.foundAsset.id}/assign`,
      body: { employeeId: this.editingId, notes: this.assignPanel.notes || '' }
    }).subscribe({
      next: () => { this.assignPanel.saving = false; this.closeAssignPanel(); this.loadEmpAssets(this.editingId!); },
      error: (err: any) => { this.assignPanel.saving = false; this.assignPanel.lookupError = this.errorMessage(err, 'Could not assign asset.'); }
    });
  }

  returnEmpAsset(asset: any, index: number): void {
    if (!confirm(`Return "${asset.name || asset.assetCode}" to inventory?`)) return;
    this.rest.request({ method: 'POST', url: `/api/app/asset/${asset.id}/return`, body: {} }).subscribe({
      next: () => {
        const assets = [...(this.form.assets || [])];
        assets[index] = { ...assets[index], status: 'Available' };
        this.form.assets = assets;
      },
      error: (err: any) => { this.formError = this.errorMessage(err, 'Could not return asset.'); }
    });
  }

  // ── Status actions ─────────────────────────────────────────────────────────

  openStatusAction(emp: any): void {
    this.statusTarget  = emp;
    this.statusForm    = { confirmationDate: this.todayDate, noticeStartDate: this.todayDate, lastWorkingDate: '', exitReason: '', notes: '', exitDate: this.todayDate };
    this.statusError   = '';
    this.statusSaving  = false;
    this.showStatusModal = true;
  }

  closeStatusModal(): void {
    this.showStatusModal = false;
    this.statusTarget    = null;
    this.statusError     = '';
  }

  submitConfirmProbation(): void {
    if (!this.statusTarget) return;
    if (this.statusForm.confirmationDate && this.statusTarget.dateOfJoining &&
        new Date(this.statusForm.confirmationDate) < new Date(this.statusTarget.dateOfJoining)) {
      this.statusError = 'Confirmation date cannot be before the date of joining.';
      return;
    }
    this.statusSaving = true;
    this.rest.request({ method: 'PUT', url: `/api/app/employee/${this.statusTarget.id}/confirm-probation`, body: { confirmationDate: this.statusForm.confirmationDate || null } })
      .subscribe({
        next: () => { this.statusSaving = false; this.closeStatusModal(); this.loadEmployees(); },
        error: (err: any) => { this.statusSaving = false; this.statusError = this.errorMessage(err, 'Could not confirm probation.'); }
      });
  }

  submitStartNotice(): void {
    if (!this.statusTarget) return;
    if (!this.statusForm.noticeStartDate) { this.statusError = 'Notice start date is required.'; return; }
    if (this.statusTarget.dateOfJoining && new Date(this.statusForm.noticeStartDate) < new Date(this.statusTarget.dateOfJoining)) {
      this.statusError = 'Notice start date cannot be before the date of joining.';
      return;
    }
    if (this.statusForm.lastWorkingDate && new Date(this.statusForm.lastWorkingDate) < new Date(this.statusForm.noticeStartDate)) {
      this.statusError = 'Last working date cannot be before the notice start date.';
      return;
    }
    this.statusSaving = true;
    this.rest.request({
      method: 'PUT', url: `/api/app/employee/${this.statusTarget.id}/start-notice`,
      body: { noticeStartDate: this.statusForm.noticeStartDate, lastWorkingDate: this.statusForm.lastWorkingDate || null, exitReason: this.statusForm.exitReason || '', notes: this.statusForm.notes || '' }
    }).subscribe({
      next: () => { this.statusSaving = false; this.closeStatusModal(); this.loadEmployees(); },
      error: (err: any) => { this.statusSaving = false; this.statusError = this.errorMessage(err, 'Could not start notice period.'); }
    });
  }

  submitExit(): void {
    if (!this.statusTarget) return;
    if (this.statusForm.exitDate && this.statusTarget.dateOfJoining &&
        new Date(this.statusForm.exitDate) < new Date(this.statusTarget.dateOfJoining)) {
      this.statusError = 'Exit date cannot be before the date of joining.';
      return;
    }
    if (this.statusForm.exitDate && this.statusTarget.lastWorkingDate &&
        new Date(this.statusForm.exitDate) < new Date(this.statusTarget.lastWorkingDate)) {
      this.statusError = 'Exit date cannot be before the last working date.';
      return;
    }
    const name = `${this.statusTarget.firstName} ${this.statusTarget.lastName}`;
    this.confirmation.warn(
      `Confirm exit for ${name}? This will mark them as exited and deactivate their account.`,
      'Process Exit'
    ).subscribe((status: Confirmation.Status) => {
      if (status !== Confirmation.Status.confirm) return;
      this.statusSaving = true;
      this.rest.request({ method: 'PUT', url: `/api/app/employee/${this.statusTarget.id}/exit`, body: { exitDate: this.statusForm.exitDate || null } })
        .subscribe({
          next: () => { this.statusSaving = false; this.closeStatusModal(); this.loadEmployees(); },
          error: (err: any) => { this.statusSaving = false; this.statusError = this.errorMessage(err, 'Could not process exit.'); }
        });
    });
  }

  trackById(_: number, item: any) { return item.id; }

  stageLabel(value: string): string {
    const map: Record<string, string> = { Probation: 'Probation', Active: 'Active', NoticeP: 'Notice Period', Resigned: 'Resigned', Exited: 'Exited', FullTime: 'Full Time' };
    return map[value] || value || '--';
  }

  statusBadgeClass(status: string): string {
    const map: Record<string, string> = {
      Probation: 'bg-warning-subtle text-warning',
      Active:    'bg-success-subtle text-success',
      NoticeP:   'bg-info-subtle text-info',
      Resigned:  'bg-danger-subtle text-danger',
      Exited:    'bg-danger-subtle text-danger',
    };
    return map[status] || 'bg-secondary-subtle text-secondary';
  }

  // ── Validation ─────────────────────────────────────────────────────────────

  private runEmpValidation(f: any): Record<string, string> {
    const errors: Record<string, string> = {};
    const NAME   = /^[A-Za-z][A-Za-z .'-]{0,49}$/;
    const MOBILE = /^[6-9]\d{9}$/;
    const EMAIL  = /^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$/;

    // ── Personal ──────────────────────────────────────────────────────────
    if (!f.firstName?.trim())              errors['firstName'] = 'First name is required.';
    else if (!NAME.test(f.firstName.trim())) errors['firstName'] = 'Enter a valid first name (letters only).';
    if (!f.lastName?.trim())               errors['lastName'] = 'Last name is required.';
    else if (!NAME.test(f.lastName.trim())) errors['lastName'] = 'Enter a valid last name (letters only).';
    if (f.middleName && !NAME.test(f.middleName.trim()))
      errors['middleName'] = 'Enter a valid middle name (letters only).';

    if (!f.email?.trim())                  errors['email'] = 'Email is required.';
    else if (!EMAIL.test(f.email.trim()))  errors['email'] = 'Enter a valid email address.';

    if (!f.phone?.trim())                  errors['phone'] = 'Mobile number is required.';
    else if (!MOBILE.test(f.phone))        errors['phone'] = 'Enter a valid 10-digit mobile number (starts with 6-9).';

    if (f.alternatePhone) {
      if (!MOBILE.test(f.alternatePhone))       errors['alternatePhone'] = 'Enter a valid 10-digit mobile number (starts with 6-9).';
      else if (f.alternatePhone === f.phone)    errors['alternatePhone'] = 'Alternate phone cannot be the same as the mobile number.';
    }

    if (!f.dateOfBirth)                    errors['dateOfBirth'] = 'Date of birth is required.';
    if (!f.gender)                         errors['gender'] = 'Gender is required.';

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

    // ── Employment ────────────────────────────────────────────────────────
    if (!f.employeeCode?.trim())           errors['employeeCode'] = 'Employee code is required.';
    else if (!/^[A-Za-z0-9][A-Za-z0-9\-\/]{1,29}$/.test(f.employeeCode.trim()))
                                            errors['employeeCode'] = 'Employee code must be alphanumeric (dashes/slashes allowed), 2-30 characters.';
    if (!f.dateOfJoining)                  errors['dateOfJoining'] = 'Date of joining is required.';
    else if (f.dateOfBirth && new Date(f.dateOfJoining) <= new Date(f.dateOfBirth))
                                            errors['dateOfJoining'] = 'Date of joining cannot be before or on the date of birth.';
    if (!f.employmentType)                 errors['employmentType'] = 'Employment type is required.';
    if (!f.departmentId)                   errors['departmentId'] = 'Organization is required.';
    if (!f.designationId)                  errors['designationId'] = 'Designation is required.';
    if (!f.branchId)                       errors['branchId'] = 'Branch is required.';
    if (!f.shiftId)                        errors['shiftId'] = 'Shift is required.';
    if (f.workEmail && !EMAIL.test(f.workEmail.trim()))
      errors['workEmail'] = 'Enter a valid work email address.';

    // ── Probation & Notice ────────────────────────────────────────────────
    if (f.probationDuration !== null && f.probationDuration !== '' && Number(f.probationDuration) < 0)
      errors['probationDuration'] = 'Probation duration cannot be negative.';
    else if (f.probationDuration !== null && f.probationDuration !== '' && Number(f.probationDuration) > 36)
      errors['probationDuration'] = 'Probation duration seems unrealistically long (max 36).';
    if (f.noticePeriodDays !== null && f.noticePeriodDays !== '' && Number(f.noticePeriodDays) < 0)
      errors['noticePeriodDays'] = 'Notice period cannot be negative.';
    else if (f.noticePeriodDays !== null && f.noticePeriodDays !== '' && Number(f.noticePeriodDays) > 365)
      errors['noticePeriodDays'] = 'Notice period cannot exceed 365 days.';

    // ── Bank / Statutory ──────────────────────────────────────────────────
    if (f.uanNumber && !/^\d{12}$/.test(f.uanNumber))
      errors['uanNumber'] = 'UAN must be exactly 12 digits.';
    if (f.pfNumber && !/^[A-Za-z0-9\/]{10,30}$/.test(f.pfNumber))
      errors['pfNumber'] = 'Enter a valid PF number (e.g. MH/BAN/0012345/000/0001234).';
    if (f.esicNumber && !/^\d{10}$|^\d{17}$/.test(f.esicNumber))
      errors['esicNumber'] = 'ESIC number must be 10 or 17 digits.';
    if (f.bankAccountNumber && !/^\d{9,18}$/.test(f.bankAccountNumber))
      errors['bankAccountNumber'] = 'Enter a valid bank account number (9-18 digits).';
    if (f.ifscCode && !/^[A-Z]{4}0[A-Z0-9]{6}$/.test(f.ifscCode.toUpperCase()))
      errors['ifscCode'] = 'Enter a valid IFSC code (e.g. SBIN0001234).';
    if (f.bankAccountHolder && !NAME.test(f.bankAccountHolder.trim()))
      errors['bankAccountHolder'] = 'Enter a valid account holder name (letters only).';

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

  // ── Helpers ────────────────────────────────────────────────────────────────

  private emptyForm(): any {
    return {
      employeeCode: '', firstName: '', middleName: '', lastName: '', email: '', phone: '', alternatePhone: '',
      dateOfBirth: '', dateOfJoining: this.today(), gender: '', maritalStatus: 'Single', bloodGroup: '',
      employmentType: 'FullTime', departmentId: '', designationId: '', role: '', branchId: '', shiftId: '', reportingManagerId: '',
      workEmail: '', workLocationType: '',
      probationDuration: 3, probationUnit: 'months', noticePeriodDays: 30, noticeBuyout: 'managerDiscretion',
      noticePreference: '', probationNotes: '', noticePeriodNotes: '', confirmationStatus: '', exitReason: '',
      salaryStructureId: null,
      panNumber: '', aadharNumber: '', passportNumber: '', passportExpiry: '', drivingLicense: '',
      uanNumber: '', pfNumber: '', esicNumber: '',
      bankName: '', bankAccountNumber: '', ifscCode: '', bankAccountHolder: '', bankBranch: '', bankAccountType: '',
      assets: [],
      permanentAddress: '', currentAddress: '', city: '', state: '', pinCode: '', country: 'India',
      emergencyContactName: '', emergencyRelation: '', emergencyPhone: '',
      educations: [], experiences: [], skills: '', primarySkill: '', primarySkillYears: null, languages: '',
      documentSummary: '', documents: [this.emptyDocument()],
    };
  }

  private emptyDocument(): any {
    return { documentType: '', documentNumber: '', documentReference: '', notes: '', hasFile: false, contentType: '', fileContentBase64: null };
  }

  private today(): string { return new Date().toISOString().split('T')[0]; }

  private toInputDate(value: any): string {
    if (!value) return '';
    if (typeof value === 'string') return value.split('T')[0];
    return new Date(value).toISOString().split('T')[0];
  }

  private toApiDate(value: any): string { return `${this.toInputDate(value)}T00:00:00`; }

  private toApiDateOrNull(value: any): string | null { return value ? this.toApiDate(value) : null; }

  private toNumberOrNull(v: any): number | null { return v !== null && v !== undefined && v !== '' ? Number(v) : null; }

  private errorMessage(err: any, fallback: string): string {
    return err?.error?.error?.message || err?.error?.message || err?.message || fallback;
  }

}