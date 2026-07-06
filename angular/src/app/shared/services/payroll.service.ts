import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { PayslipDto, PayrollRunDto, SalaryStructureDto, SetSalaryDto, PagedResult } from '../api/models';

@Injectable({ providedIn: 'root' })
export class PayrollService {
  constructor(private rest: RestService) {}

  getMyPayslips(params?: { maxResultCount?: number }): Observable<PagedResult<PayslipDto>> {
    return this.rest.request<void, PagedResult<PayslipDto>>({ method: 'GET', url: '/api/app/payroll/my-payslips', params: params as any });
  }
  getPayrollRuns(params?: { maxResultCount?: number }): Observable<PagedResult<PayrollRunDto>> {
    return this.rest.request<void, PagedResult<PayrollRunDto>>({ method: 'GET', url: '/api/app/payroll/payroll-runs', params: params as any });
  }
  getCurrentSalary(employeeId: string): Observable<SalaryStructureDto> {
    return this.rest.request<void, SalaryStructureDto>({ method: 'GET', url: '/api/app/payroll/current-salary', params: { employeeId } as any });
  }
  setSalaryStructure(body: SetSalaryDto): Observable<void> {
    return this.rest.request<SetSalaryDto, void>({ method: 'POST', url: '/api/app/payroll/set-salary-structure', body });
  }
  initiateRun(month: number, year: number): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: `/api/app/payroll/initiate-payroll-run?month=${month}&year=${year}`, body: {} });
  }
  finalizeRun(id: string): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: `/api/app/payroll/${id}/finalize-payroll-run`, body: {} });
  }
}
