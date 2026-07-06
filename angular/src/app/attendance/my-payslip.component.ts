import { Component, OnInit } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RestService } from '@abp/ng.core';

interface MyPayslip {
  id: string;
  payrollRunId: string;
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
  creationTime: string;
}

@Component({
  selector: 'app-my-payslip',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './my-payslip.component.html',
  // No styleUrls — the template is now pure Bootstrap utility/component
  // classes, so there's no component-specific CSS left to load.
})
export class MyPayslipComponent implements OnInit {
  payslips: MyPayslip[] = [];
  loading = false;
  error = '';
  selectedSlip: MyPayslip | null = null;
  printing = false;

  // Month labels lookup — payslips don't carry month directly;
  // we derive from creationTime (payroll run is created in that month)
  readonly months = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];

  constructor(private rest: RestService) {}

  ngOnInit() {
    this.loadPayslips();
  }

  loadPayslips() {
    this.loading = true;
    this.error = '';
    this.rest.request<any, MyPayslip[]>({ method: 'GET', url: '/api/app/payroll/my-payslips' })
      .subscribe({
        next: r => { this.payslips = r || []; this.loading = false; },
        error: (err: any) => {
          this.loading = false;
          this.error = err?.error?.error?.message || 'Failed to load payslips.';
        }
      });
  }

  openSlip(slip: MyPayslip) {
    this.selectedSlip = slip;
  }

  closeSlip() {
    this.selectedSlip = null;
  }

  monthLabel(dateStr: string): string {
    const d = new Date(dateStr);
    return `${this.months[d.getMonth()]} ${d.getFullYear()}`;
  }

  printSlip() {
    window.print();
  }

  getVerifiedLabel(slip: MyPayslip): string {
    return slip.isVerified ? 'Verified' : 'Pending';
  }
}