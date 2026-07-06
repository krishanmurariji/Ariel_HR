import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { RestService } from '@abp/ng.core';
import { forkJoin } from 'rxjs';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

// ── Interfaces ────────────────────────────────────────────────────────────────

interface PayrollRun {
  id: string;
  month: number;
  year: number;
  status: string;
  periodLabel: string;
  totalGross: number;
  totalNet: number;
  totalDeductions: number;
  employeeCount: number;
  processedAt: string | null;
  creationTime: string;
}

interface PayslipDetail {
  id: string;
  payrollRunId: string;
  employeeId: string;
  employeeName: string;
  employeeCode: string;
  // Attendance
  workingDays: number;
  presentDays: number;
  halfDays: number;
  leaveDays: number;
  holidayDays: number;
  absentDays: number;
  lopDays: number;
  lopDeduction: number;
  // Earnings
  grossSalary: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  otherEarnings: number;
  // Deductions
  pfEmployee: number;
  pfEmployer: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
  otherDeductions: number;
  // Totals
  totalEarnings: number;
  totalDeductions: number;
  netPay: number;
  // Status
  isVerified: boolean;
  verifiedAt: string | null;
}

interface EditForm {
  workingDays: number;
  presentDays: number;
  halfDays: number;
  leaveDays: number;
  holidayDays: number;
  absentDays: number;
  lopDays: number;
  lopDeduction: number;
  grossSalary: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  otherEarnings: number;
  pfEmployee: number;
  pfEmployer: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
  otherDeductions: number;
  totalEarnings: number;
  totalDeductions: number;
  netPay: number;
}

interface SalaryStructure {
  id: string;
  name: string;
  pfApplicable: boolean;
  esicApplicable: boolean;
  ptState: string;
  grossSalary: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  transportAllowance: number;
  medicalAllowance: number;
  pfEmployee: number;
  pfEmployer: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
  netSalary: number;
  ctcMonthly: number;
  ctcAnnual: number;
}

interface StructureForm {
  name: string;
  pfApplicable: boolean;
  esicApplicable: boolean;
  ptState: string;
  grossSalary: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  transportAllowance: number;
  medicalAllowance: number;
  pfEmployee: number;
  pfEmployer: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
}

// ── Component ─────────────────────────────────────────────────────────────────

@Component({
  selector: 'app-payroll',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './payroll.component.html',
})
export class PayrollComponent implements OnInit {

  // ── Tab / navigation ──────────────────────────────────────────────────────
  tab = 'runs';

  // ── Payroll runs ──────────────────────────────────────────────────────────
  runs: PayrollRun[] = [];
  runsLoading = false;
  runsError = '';
  expandedRunId: string | null = null;

  // ── Runs pagination ───────────────────────────────────────────────────────
  runsPage = 0;
  runsPageSize = 15;

  get pagedRuns(): PayrollRun[] {
    return this.runs.slice(this.runsPage * this.runsPageSize, (this.runsPage + 1) * this.runsPageSize);
  }

  // ── Payslips (loaded per-run on demand) ───────────────────────────────────
  runPayslips: { [runId: string]: PayslipDetail[] } = {};
  payslipsLoading: { [runId: string]: boolean } = {};
  payslipsError: { [runId: string]: string } = {};

  // ── Payslips pagination (per run) ─────────────────────────────────────────
  payslipPage: { [runId: string]: number } = {};
  readonly payslipPageSize = 15;

  pagedPayslips(runId: string, slips: PayslipDetail[]): PayslipDetail[] {
    const page = this.payslipPage[runId] || 0;
    return slips.slice(page * this.payslipPageSize, (page + 1) * this.payslipPageSize);
  }

  onPayslipPageChange(runId: string, page: number): void {
    this.payslipPage[runId] = page;
  }

  // ── Inline edit ───────────────────────────────────────────────────────────
  expandedPayslipId: string | null = null;
  editForm: EditForm | null = null;
  savingPayslipId: string | null = null;
  saveError = '';

  // ── Verify ───────────────────────────────────────────────────────────────
  verifyingPayslipId: string | null = null;
  verifyingAll: { [runId: string]: boolean } = {};

  // ── Initiate modal ────────────────────────────────────────────────────────
  showInitiateModal = false;
  runMonth = new Date().getMonth() + 1;
  runYear = new Date().getFullYear();
  initiating = false;
  initiateError = '';

  // ── Finalize confirm ──────────────────────────────────────────────────────
  finalizingRunId: string | null = null;
  finalizeConfirmId: string | null = null;

  // ── Salary structures ─────────────────────────────────────────────────────
  structures: SalaryStructure[] = [];
  structuresLoading = false;
  structureError = '';
  showStructureModal = false;
  editingStructureId: string | null = null;
  structureForm: StructureForm = this.emptyForm();
  structureFormError = '';
  structureSaving = false;
  deleteTargetId: string | null = null;
  deleteTargetName = '';
  deletingStructure = false;

  readonly months = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];
  readonly years = Array.from({ length: 5 }, (_, i) => new Date().getFullYear() - 2 + i);

  readonly PT_STATES = [
    { value: '', label: 'None / Not Applicable' },
    { value: 'Andhra Pradesh', label: 'Andhra Pradesh (Rs.200)' },
    { value: 'Assam', label: 'Assam (Rs.208)' },
    { value: 'Gujarat', label: 'Gujarat (Rs.200)' },
    { value: 'Karnataka', label: 'Karnataka (Rs.200)' },
    { value: 'Kerala', label: 'Kerala (Rs.208)' },
    { value: 'Madhya Pradesh', label: 'Madhya Pradesh (Rs.208)' },
    { value: 'Maharashtra', label: 'Maharashtra (Rs.200)' },
    { value: 'Tamil Nadu', label: 'Tamil Nadu (Rs.208)' },
    { value: 'Telangana', label: 'Telangana (Rs.200)' },
    { value: 'West Bengal', label: 'West Bengal (Rs.200)' },
  ];

  constructor(private rest: RestService, private route: ActivatedRoute, private router: Router) {}

  ngOnInit() {
    const routeTab = this.route.snapshot.data['tab'];
    if (routeTab === 'structures') {
      this.tab = 'structures';
      this.loadStructures();
    } else {
      this.tab = 'runs';
      this.loadRuns();
    }
  }

  // ── Runs ──────────────────────────────────────────────────────────────────

  loadRuns() {
    this.runsLoading = true;
    this.runsError = '';
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/payroll-runs', params: { maxResultCount: 50 } })
      .subscribe({
        next: r => { this.runs = r.items || []; this.runsLoading = false; this.runsPage = 0; },
        error: (err: any) => { this.runsLoading = false; this.runsError = err?.error?.error?.message || 'Failed to load runs.'; }
      });
  }

  toggleRun(runId: string) {
    if (this.expandedRunId === runId) {
      this.expandedRunId = null;
    } else {
      this.expandedRunId = runId;
      this.cancelEdit();
      this.payslipPage[runId] = 0;
      if (!this.runPayslips[runId]) this.loadPayslips(runId);
    }
  }

  loadPayslips(runId: string) {
    this.payslipsLoading[runId] = true;
    this.payslipsError[runId] = '';
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/payroll/${runId}/payroll-run-payslips` })
      .subscribe({
        next: (r: PayslipDetail[]) => {
          this.runPayslips[runId] = r || [];
          this.payslipsLoading[runId] = false;
          this.payslipPage[runId] = 0;
        },
        error: (err: any) => {
          this.payslipsLoading[runId] = false;
          this.payslipsError[runId] = err?.error?.error?.message || 'Failed to load payslips.';
        }
      });
  }

  initiateRun() {
    this.initiating = true;
    this.initiateError = '';
    this.rest.request({ method: 'POST', url: `/api/app/payroll/initiate-payroll-run?month=${this.runMonth}&year=${this.runYear}`, body: {} })
      .subscribe({
        next: () => {
          this.initiating = false;
          this.showInitiateModal = false;
          this.loadRuns();
        },
        error: (err: any) => {
          this.initiating = false;
          this.initiateError = err?.error?.error?.message || 'Failed to initiate payroll run.';
        }
      });
  }

  requestFinalize(run: PayrollRun) {
    this.finalizeConfirmId = run.id;
  }

  finalizeRun(runId: string) {
    this.finalizingRunId = runId;
    this.finalizeConfirmId = null;
    this.rest.request({ method: 'POST', url: `/api/app/payroll/${runId}/finalize-payroll-run`, body: {} })
      .subscribe({
        next: () => { this.finalizingRunId = null; this.loadRuns(); },
        error: () => { this.finalizingRunId = null; }
      });
  }

  // ── Inline edit ───────────────────────────────────────────────────────────

  openEdit(slip: PayslipDetail) {
    this.expandedPayslipId = slip.id;
    this.saveError = '';
    this.editForm = {
      workingDays: slip.workingDays,
      presentDays: slip.presentDays,
      halfDays: slip.halfDays,
      leaveDays: slip.leaveDays,
      holidayDays: slip.holidayDays,
      absentDays: slip.absentDays,
      lopDays: slip.lopDays,
      lopDeduction: slip.lopDeduction,
      grossSalary: slip.grossSalary,
      basicSalary: slip.basicSalary,
      hra: slip.hra,
      specialAllowance: slip.specialAllowance,
      otherEarnings: slip.otherEarnings,
      pfEmployee: slip.pfEmployee,
      pfEmployer: slip.pfEmployer,
      esiEmployee: slip.esiEmployee,
      esiEmployer: slip.esiEmployer,
      professionalTax: slip.professionalTax,
      tds: slip.tds,
      otherDeductions: slip.otherDeductions,
      totalEarnings: slip.totalEarnings,
      totalDeductions: slip.totalDeductions,
      netPay: slip.netPay,
    };
  }

  cancelEdit() {
    this.expandedPayslipId = null;
    this.editForm = null;
    this.saveError = '';
  }

  // Recompute LOP days and deduction from attendance inputs, then recompute net
  recomputeLop() {
    if (!this.editForm) return;
    const f = this.editForm;
    const payable = (f.presentDays || 0) + (f.halfDays || 0) * 0.5 + (f.leaveDays || 0) + (f.holidayDays || 0);
    f.lopDays = Math.max(0, Math.floor((f.workingDays || 0) - payable));
    const wd = f.workingDays || 0;
    f.lopDeduction = wd > 0 ? this.r2((f.grossSalary || 0) / wd * f.lopDays) : 0;
    this.recomputeNet();
  }

  // Recompute totals and net from salary / deduction inputs
  recomputeNet() {
    if (!this.editForm) return;
    const f = this.editForm;
    f.totalEarnings  = this.r2((f.grossSalary || 0) + (f.otherEarnings || 0));
    f.totalDeductions = this.r2(
      (f.pfEmployee || 0) + (f.esiEmployee || 0) +
      (f.professionalTax || 0) + (f.tds || 0) +
      (f.otherDeductions || 0) + (f.lopDeduction || 0)
    );
    f.netPay = this.r2(f.totalEarnings - f.totalDeductions);
  }

  savePayslip(slip: PayslipDetail) {
    if (!this.editForm) return;
    this.savingPayslipId = slip.id;
    this.saveError = '';
    const f = this.editForm;
    const body = {
      workingDays: f.workingDays, presentDays: f.presentDays,
      halfDays: f.halfDays, leaveDays: f.leaveDays,
      holidayDays: f.holidayDays, absentDays: f.absentDays,
      lopDays: f.lopDays, lopDeduction: f.lopDeduction,
      grossSalary: f.grossSalary, basicSalary: f.basicSalary,
      hRA: f.hra, specialAllowance: f.specialAllowance,
      otherEarnings: f.otherEarnings,
      pFEmployee: f.pfEmployee, pFEmployer: f.pfEmployer,
      eSIEmployee: f.esiEmployee, eSIEmployer: f.esiEmployer,
      professionalTax: f.professionalTax, tDS: f.tds,
      otherDeductions: f.otherDeductions,
      totalEarnings: f.totalEarnings,
      totalDeductions: f.totalDeductions,
      netPay: f.netPay,
    };
    this.rest.request<any, any>({ method: 'PUT', url: `/api/app/payroll/${slip.id}/payslip`, body })
      .subscribe({
        next: (updated: PayslipDetail) => {
          const slips = this.runPayslips[slip.payrollRunId];
          if (slips) {
            const idx = slips.findIndex(s => s.id === slip.id);
            if (idx >= 0) slips[idx] = updated;
          }
          this.savingPayslipId = null;
          this.cancelEdit();
          // Refresh run totals
          const run = this.runs.find(r => r.id === slip.payrollRunId);
          if (run) this.refreshRunTotals(slip.payrollRunId);
        },
        error: (err: any) => {
          this.savingPayslipId = null;
          this.saveError = err?.error?.error?.message || 'Save failed.';
        }
      });
  }

  refreshRunTotals(runId: string) {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/payroll-runs', params: { maxResultCount: 50 } })
      .subscribe({ next: r => {
        const updated = (r.items || []).find((x: PayrollRun) => x.id === runId);
        if (updated) {
          const idx = this.runs.findIndex(r => r.id === runId);
          if (idx >= 0) this.runs[idx] = updated;
        }
      }});
  }

  // ── Verify ───────────────────────────────────────────────────────────────

  verifyPayslip(slip: PayslipDetail) {
    this.verifyingPayslipId = slip.id;
    this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${slip.id}/verify-payslip`, body: {} })
      .subscribe({
        next: (updated: PayslipDetail) => {
          this.applySlipUpdate(slip.payrollRunId, updated);
          this.verifyingPayslipId = null;
        },
        error: () => { this.verifyingPayslipId = null; }
      });
  }

  unverifyPayslip(slip: PayslipDetail) {
    this.verifyingPayslipId = slip.id;
    this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${slip.id}/unverify-payslip`, body: {} })
      .subscribe({
        next: (updated: PayslipDetail) => {
          this.applySlipUpdate(slip.payrollRunId, updated);
          this.verifyingPayslipId = null;
        },
        error: () => { this.verifyingPayslipId = null; }
      });
  }

  verifyAll(runId: string) {
    const unverified = (this.runPayslips[runId] || []).filter(s => !s.isVerified);
    if (!unverified.length) return;
    this.verifyingAll[runId] = true;
    const requests = unverified.map(s =>
      this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${s.id}/verify-payslip`, body: {} })
    );
    forkJoin(requests).subscribe({
      next: (results: any[]) => {
        results.forEach((updated, i) => this.applySlipUpdate(runId, updated));
        this.verifyingAll[runId] = false;
      },
      error: () => { this.verifyingAll[runId] = false; }
    });
  }

  private applySlipUpdate(runId: string, updated: PayslipDetail) {
    const slips = this.runPayslips[runId];
    if (!slips) return;
    const idx = slips.findIndex(s => s.id === updated.id);
    if (idx >= 0) slips[idx] = updated;
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  countVerified(slips: PayslipDetail[]): number {
    return slips.filter(s => s.isVerified).length;
  }

  sumField(slips: PayslipDetail[], field: keyof PayslipDetail): number {
    return slips.reduce((acc, s) => acc + (Number(s[field]) || 0), 0);
  }

  getStatusClass(status: string): string {
    return {
      'Draft': 'badge-draft',
      'Processing': 'badge-processing',
      'Paid': 'badge-paid',
    }[status] || 'badge-draft';
  }

  getMonthName(m: number): string {
    return this.months[(m - 1)] || '';
  }

  trackByRun(_: number, r: PayrollRun): string { return r.id; }
  trackBySlip(_: number, s: PayslipDetail): string { return s.id; }

  private r2(v: number): number { return Math.round(v * 100) / 100; }

  // ── Salary structures ─────────────────────────────────────────────────────

  loadStructures() {
    this.structuresLoading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/salary-structures' })
      .subscribe({
        next: r => { this.structures = r || []; this.structuresLoading = false; },
        error: () => { this.structuresLoading = false; }
      });
  }

  onTabChange(t: string) {
    this.router.navigate(['/payroll', t]);
  }

  openCreateStructure() {
    this.editingStructureId = null;
    this.structureForm = this.emptyForm();
    this.structureFormError = '';
    this.showStructureModal = true;
  }

  openEditStructure(s: SalaryStructure) {
    this.editingStructureId = s.id;
    this.structureForm = {
      name: s.name, pfApplicable: s.pfApplicable, esicApplicable: s.esicApplicable,
      ptState: s.ptState || '', grossSalary: s.grossSalary, basicSalary: s.basicSalary,
      hra: s.hra, specialAllowance: s.specialAllowance,
      transportAllowance: s.transportAllowance, medicalAllowance: s.medicalAllowance,
      pfEmployee: s.pfEmployee, pfEmployer: s.pfEmployer,
      esiEmployee: s.esiEmployee, esiEmployer: s.esiEmployer,
      professionalTax: s.professionalTax, tds: s.tds,
    };
    this.structureFormError = '';
    this.showStructureModal = true;
  }

  onGrossChange() {
    const gross = Number(this.structureForm.grossSalary) || 0;
    if (gross <= 0) return;
    const basic   = this.r2(gross * 0.4);
    const hra     = this.r2(basic * 0.5);
    const special = this.r2(gross - basic - hra);
    this.structureForm.basicSalary = basic;
    this.structureForm.hra = hra;
    this.structureForm.specialAllowance = special;
    this.recomputePF(); this.recomputeESI();
  }

  onPfApplicableChange() { this.recomputePF(); }
  onEsicApplicableChange() { this.recomputeESI(); }
  onPtStateChange() { this.structureForm.professionalTax = this.getPtAmount(this.structureForm.ptState); }
  onBasicChange() { this.recomputePF(); }

  recomputePF() {
    const basic = Number(this.structureForm.basicSalary) || 0;
    const pf = this.structureForm.pfApplicable ? this.r2(Math.min(basic * 0.12, 1800)) : 0;
    this.structureForm.pfEmployee = pf;
    this.structureForm.pfEmployer = pf;
  }

  recomputeESI() {
    const gross = Number(this.structureForm.grossSalary) || 0;
    if (this.structureForm.esicApplicable && gross <= 21000) {
      this.structureForm.esiEmployee = this.r2(gross * 0.0075);
      this.structureForm.esiEmployer = this.r2(gross * 0.0325);
    } else {
      this.structureForm.esiEmployee = 0;
      this.structureForm.esiEmployer = 0;
    }
  }

  get computedNet(): number {
    const f = this.structureForm;
    return this.r2((Number(f.grossSalary) || 0) - (Number(f.pfEmployee) || 0)
      - (Number(f.esiEmployee) || 0) - (Number(f.professionalTax) || 0) - (Number(f.tds) || 0));
  }

  get computedCtcMonthly(): number {
    return this.r2((Number(this.structureForm.grossSalary) || 0)
      + (Number(this.structureForm.pfEmployer) || 0)
      + (Number(this.structureForm.esiEmployer) || 0));
  }

  get computedCtcAnnual(): number { return this.r2(this.computedCtcMonthly * 12); }

  saveStructure() {
    if (!this.structureForm.name?.trim()) { this.structureFormError = 'Name is required.'; return; }
    if (!this.structureForm.grossSalary || Number(this.structureForm.grossSalary) <= 0) {
      this.structureFormError = 'Gross salary must be greater than 0.'; return;
    }
    this.structureSaving = true; this.structureFormError = '';
    const body = {
      name: this.structureForm.name.trim(),
      pfApplicable: this.structureForm.pfApplicable, esicApplicable: this.structureForm.esicApplicable,
      ptState: this.structureForm.ptState || '',
      grossSalary: Number(this.structureForm.grossSalary), basicSalary: Number(this.structureForm.basicSalary),
      hRA: Number(this.structureForm.hra), specialAllowance: Number(this.structureForm.specialAllowance),
      transportAllowance: Number(this.structureForm.transportAllowance),
      medicalAllowance: Number(this.structureForm.medicalAllowance),
      pFEmployee: Number(this.structureForm.pfEmployee), pFEmployer: Number(this.structureForm.pfEmployer),
      eSIEmployee: Number(this.structureForm.esiEmployee), eSIEmployer: Number(this.structureForm.esiEmployer),
      professionalTax: Number(this.structureForm.professionalTax), tDS: Number(this.structureForm.tds),
    };
    const req = this.editingStructureId
      ? this.rest.request({ method: 'PUT', url: `/api/app/payroll/${this.editingStructureId}/salary-structure`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/payroll/salary-structure', body });
    req.subscribe({
      next: () => { this.structureSaving = false; this.showStructureModal = false; this.loadStructures(); },
      error: (err: any) => { this.structureSaving = false; this.structureFormError = err?.error?.error?.message || 'Save failed.'; }
    });
  }

  confirmDeleteStructure(s: SalaryStructure) { this.deleteTargetId = s.id; this.deleteTargetName = s.name; }

  doDeleteStructure() {
    if (!this.deleteTargetId) return;
    this.deletingStructure = true;
    this.rest.request({ method: 'DELETE', url: `/api/app/payroll/${this.deleteTargetId}/salary-structure` })
      .subscribe({
        next: () => { this.deletingStructure = false; this.deleteTargetId = null; this.loadStructures(); },
        error: (err: any) => {
          this.deletingStructure = false;
          this.structureError = err?.error?.error?.message || 'Delete failed.';
          this.deleteTargetId = null;
        }
      });
  }

  private emptyForm(): StructureForm {
    return {
      name: '', pfApplicable: true, esicApplicable: false, ptState: '',
      grossSalary: 0, basicSalary: 0, hra: 0, specialAllowance: 0,
      transportAllowance: 0, medicalAllowance: 0,
      pfEmployee: 0, pfEmployer: 0, esiEmployee: 0, esiEmployer: 0,
      professionalTax: 0, tds: 0,
    };
  }

  private getPtAmount(state: string): number {
    switch ((state || '').trim().toLowerCase()) {
      case 'maharashtra': case 'karnataka': case 'gujarat':
      case 'west bengal': case 'andhra pradesh': case 'telangana': return 200;
      case 'tamil nadu': case 'madhya pradesh': case 'assam': case 'kerala': return 208;
      default: return 0;
    }
  }

  annual(monthly: number): number { return this.r2((Number(monthly) || 0) * 12); }
}
