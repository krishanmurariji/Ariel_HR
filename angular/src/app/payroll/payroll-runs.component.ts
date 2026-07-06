import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import { forkJoin } from 'rxjs';

interface PayrollRun {
  id: string; month: number; year: number; status: string; periodLabel: string;
  totalGross: number; totalNet: number; totalDeductions: number;
  employeeCount: number; processedAt: string | null; creationTime: string;
}

interface PayslipDetail {
  id: string; payrollRunId: string; employeeId: string;
  employeeName: string; employeeCode: string;
  workingDays: number; presentDays: number; halfDays: number;
  leaveDays: number; holidayDays: number; absentDays: number;
  lopDays: number; lopDeduction: number;
  grossSalary: number; basicSalary: number; hra: number;
  specialAllowance: number; otherEarnings: number;
  pfEmployee: number; pfEmployer: number; esiEmployee: number; esiEmployer: number;
  professionalTax: number; tds: number; otherDeductions: number;
  totalEarnings: number; totalDeductions: number; netPay: number;
  isVerified: boolean; verifiedAt: string | null;
}

interface EditForm {
  workingDays: number; presentDays: number; halfDays: number;
  leaveDays: number; holidayDays: number; absentDays: number;
  lopDays: number; lopDeduction: number;
  grossSalary: number; basicSalary: number; hra: number;
  specialAllowance: number; otherEarnings: number;
  pfEmployee: number; pfEmployer: number; esiEmployee: number; esiEmployer: number;
  professionalTax: number; tds: number; otherDeductions: number;
  totalEarnings: number; totalDeductions: number; netPay: number;
}

@Component({
  selector: 'app-payroll-runs',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './payroll-runs.component.html',
  // styleUrls: ['../shared/components/hr-shared.component.scss', './payroll-runs.component.scss'],
})
export class PayrollRunsComponent implements OnInit {

  runs: PayrollRun[] = [];
  runsLoading = false;
  runsError = '';
  expandedRunId: string | null = null;

  runPayslips: { [runId: string]: PayslipDetail[] } = {};
  payslipsLoading: { [runId: string]: boolean } = {};
  payslipsError: { [runId: string]: string } = {};

  expandedPayslipId: string | null = null;
  editForm: EditForm | null = null;
  savingPayslipId: string | null = null;
  saveError = '';

  verifyingPayslipId: string | null = null;
  verifyingAll: { [runId: string]: boolean } = {};

  showInitiateModal = false;
  runMonth = new Date().getMonth() + 1;
  runYear = new Date().getFullYear();
  initiating = false;
  initiateError = '';

  finalizingRunId: string | null = null;
  finalizeConfirmId: string | null = null;

  readonly months = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];
  readonly years = Array.from({ length: 5 }, (_, i) => new Date().getFullYear() - 2 + i);

  constructor(private rest: RestService) {}

  ngOnInit() { this.loadRuns(); }

  loadRuns() {
    this.runsLoading = true; this.runsError = '';
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/payroll-runs', params: { maxResultCount: 50 } })
      .subscribe({
        next: r => { this.runs = r.items || []; this.runsLoading = false; },
        error: (err: any) => { this.runsLoading = false; this.runsError = err?.error?.error?.message || 'Failed to load runs.'; }
      });
  }

  toggleRun(runId: string) {
    if (this.expandedRunId === runId) { this.expandedRunId = null; }
    else {
      this.expandedRunId = runId; this.cancelEdit();
      if (!this.runPayslips[runId]) this.loadPayslips(runId);
    }
  }

  loadPayslips(runId: string) {
    this.payslipsLoading[runId] = true; this.payslipsError[runId] = '';
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/payroll/${runId}/payroll-run-payslips` })
      .subscribe({
        next: (r: PayslipDetail[]) => { this.runPayslips[runId] = r || []; this.payslipsLoading[runId] = false; },
        error: (err: any) => { this.payslipsLoading[runId] = false; this.payslipsError[runId] = err?.error?.error?.message || 'Failed to load payslips.'; }
      });
  }

  initiateRun() {
    this.initiating = true; this.initiateError = '';
    this.rest.request({ method: 'POST', url: `/api/app/payroll/initiate-payroll-run?month=${this.runMonth}&year=${this.runYear}`, body: {} })
      .subscribe({
        next: () => { this.initiating = false; this.showInitiateModal = false; this.loadRuns(); },
        error: (err: any) => { this.initiating = false; this.initiateError = err?.error?.error?.message || 'Failed to initiate payroll run.'; }
      });
  }

  requestFinalize(run: PayrollRun) { this.finalizeConfirmId = run.id; }

  finalizeError = '';
  finalizeRun(runId: string) {
    this.finalizingRunId = runId;
    this.finalizeConfirmId = null;
    this.finalizeError = '';
    this.rest.request({ method: 'POST', url: `/api/app/payroll/${runId}/finalize-payroll-run`, body: {} })
      .subscribe({
        next: () => { this.finalizingRunId = null; this.loadRuns(); },
        error: (err: any) => {
          this.finalizingRunId = null;
          this.finalizeError = err?.error?.error?.message || 'Failed to finalize payroll run.';
        }
      });
  }

  openEdit(slip: PayslipDetail) {
    this.expandedPayslipId = slip.id; this.saveError = '';
    this.editForm = {
      workingDays: slip.workingDays, presentDays: slip.presentDays,
      halfDays: slip.halfDays, leaveDays: slip.leaveDays,
      holidayDays: slip.holidayDays, absentDays: slip.absentDays,
      lopDays: slip.lopDays, lopDeduction: slip.lopDeduction,
      grossSalary: slip.grossSalary, basicSalary: slip.basicSalary,
      hra: slip.hra, specialAllowance: slip.specialAllowance, otherEarnings: slip.otherEarnings,
      pfEmployee: slip.pfEmployee, pfEmployer: slip.pfEmployer,
      esiEmployee: slip.esiEmployee, esiEmployer: slip.esiEmployer,
      professionalTax: slip.professionalTax, tds: slip.tds, otherDeductions: slip.otherDeductions,
      totalEarnings: slip.totalEarnings, totalDeductions: slip.totalDeductions, netPay: slip.netPay,
    };
  }

  cancelEdit() { this.expandedPayslipId = null; this.editForm = null; this.saveError = ''; }

  recomputeLop() {
    if (!this.editForm) return;
    const f = this.editForm;
    const payable = (f.presentDays || 0) + (f.halfDays || 0) * 0.5 + (f.leaveDays || 0) + (f.holidayDays || 0);
    f.lopDays = Math.max(0, Math.floor((f.workingDays || 0) - payable));
    const wd = f.workingDays || 0;
    f.lopDeduction = wd > 0 ? this.r2((f.grossSalary || 0) / wd * f.lopDays) : 0;
    this.recomputeNet();
  }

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
    this.savingPayslipId = slip.id; this.saveError = '';
    const f = this.editForm;
    const body = {
      workingDays: f.workingDays, presentDays: f.presentDays,
      halfDays: f.halfDays, leaveDays: f.leaveDays,
      holidayDays: f.holidayDays, absentDays: f.absentDays,
      lopDays: f.lopDays, lopDeduction: f.lopDeduction,
      grossSalary: f.grossSalary, basicSalary: f.basicSalary,
      hRA: f.hra, specialAllowance: f.specialAllowance, otherEarnings: f.otherEarnings,
      pFEmployee: f.pfEmployee, pFEmployer: f.pfEmployer,
      eSIEmployee: f.esiEmployee, eSIEmployer: f.esiEmployer,
      professionalTax: f.professionalTax, tDS: f.tds, otherDeductions: f.otherDeductions,
      totalEarnings: f.totalEarnings, totalDeductions: f.totalDeductions, netPay: f.netPay,
    };
    this.rest.request<any, any>({ method: 'PUT', url: `/api/app/payroll/${slip.id}/payslip`, body })
      .subscribe({
        next: (updated: PayslipDetail) => {
          const slips = this.runPayslips[slip.payrollRunId];
          if (slips) { const idx = slips.findIndex(s => s.id === slip.id); if (idx >= 0) slips[idx] = updated; }
          this.savingPayslipId = null; this.cancelEdit();
          this.refreshRunTotals(slip.payrollRunId);
        },
        error: (err: any) => { this.savingPayslipId = null; this.saveError = err?.error?.error?.message || 'Save failed.'; }
      });
  }

  refreshRunTotals(runId: string) {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/payroll-runs', params: { maxResultCount: 50 } })
      .subscribe({ next: r => {
        const updated = (r.items || []).find((x: PayrollRun) => x.id === runId);
        if (updated) { const idx = this.runs.findIndex(r => r.id === runId); if (idx >= 0) this.runs[idx] = updated; }
      }});
  }

  verifyPayslip(slip: PayslipDetail) {
    this.verifyingPayslipId = slip.id;
    this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${slip.id}/verify-payslip`, body: {} })
      .subscribe({
        next: (updated: PayslipDetail) => { this.applySlipUpdate(slip.payrollRunId, updated); this.verifyingPayslipId = null; },
        error: () => { this.verifyingPayslipId = null; }
      });
  }

  unverifyPayslip(slip: PayslipDetail) {
    this.verifyingPayslipId = slip.id;
    this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${slip.id}/unverify-payslip`, body: {} })
      .subscribe({
        next: (updated: PayslipDetail) => { this.applySlipUpdate(slip.payrollRunId, updated); this.verifyingPayslipId = null; },
        error: () => { this.verifyingPayslipId = null; }
      });
  }

  verifyAll(runId: string) {
    const unverified = (this.runPayslips[runId] || []).filter(s => !s.isVerified);
    if (!unverified.length) return;
    this.verifyingAll[runId] = true;
    let pending = unverified.length;
    // Fire individual requests — forkJoin would cancel all on first error
    unverified.forEach(s => {
      this.rest.request<any, any>({ method: 'POST', url: `/api/app/payroll/${s.id}/verify-payslip`, body: {} })
        .subscribe({
          next: (updated: PayslipDetail) => {
            this.applySlipUpdate(runId, updated);
            if (--pending === 0) this.verifyingAll[runId] = false;
          },
          error: () => {
            // One slip failed — don't block others
            if (--pending === 0) this.verifyingAll[runId] = false;
          }
        });
    });
  }

  private applySlipUpdate(runId: string, updated: PayslipDetail) {
    const slips = this.runPayslips[runId]; if (!slips) return;
    const idx = slips.findIndex(s => s.id === updated.id); if (idx >= 0) slips[idx] = updated;
  }

  countVerified(slips: PayslipDetail[]): number { return slips.filter(s => s.isVerified).length; }
  sumField(slips: PayslipDetail[], field: keyof PayslipDetail): number {
    return slips.reduce((acc, s) => acc + (Number(s[field]) || 0), 0);
  }
  getStatusClass(status: string): string {
    return ({
      'Draft': 'bg-secondary-subtle text-secondary',
      'Processing': 'bg-warning-subtle text-warning',
      'Paid': 'bg-success-subtle text-success',
    } as any)[status] || 'bg-secondary-subtle text-secondary';
  }
  getMonthName(m: number): string { return this.months[(m - 1)] || ''; }
  trackByRun(_: number, r: PayrollRun): string { return r.id; }
  trackBySlip(_: number, s: PayslipDetail): string { return s.id; }
  private r2(v: number): number { return Math.round(v * 100) / 100; }
}
