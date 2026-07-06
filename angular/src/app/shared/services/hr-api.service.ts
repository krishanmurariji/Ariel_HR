import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class HrApiService {
  constructor(private rest: RestService) {}

  // ── Employees ─────────────────────────────────────
  getEmployees(params?: any): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/employee', params });
  }
  getEmployee(id: string): Observable<any> {
    return this.rest.request({ method: 'GET', url: `/api/app/employee/${id}` });
  }
  createEmployee(body: any): Observable<any> {
    return this.rest.request({ method: 'POST', url: '/api/app/employee', body });
  }
  updateEmployee(id: string, body: any): Observable<any> {
    return this.rest.request({ method: 'PUT', url: `/api/app/employee/${id}`, body });
  }
  deleteEmployee(id: string): Observable<any> {
    return this.rest.request({ method: 'DELETE', url: `/api/app/employee/${id}` });
  }

  // ── Attendance ────────────────────────────────────
  checkIn(): Observable<any> {
    return this.rest.request({ method: 'POST', url: '/api/app/attendance/check-in', body: {} });
  }
  checkOut(): Observable<any> {
    return this.rest.request({ method: 'POST', url: '/api/app/attendance/check-out', body: {} });
  }
  getAttendanceLogs(params?: any): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/attendance', params });
  }

  // ── Leaves ────────────────────────────────────────
  applyLeave(body: any): Observable<any> {
    return this.rest.request({ method: 'POST', url: '/api/app/leave/apply', body });
  }
  getMyLeaves(params?: any): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/leave/my-leaves', params });
  }
  getLeaveBalances(): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/leave/my-balances' });
  }
  approveRejectLeave(id: string, body: any): Observable<any> {
    return this.rest.request({ method: 'POST', url: `/api/app/leave/${id}/approve-reject`, body });
  }

  // ── Payroll ───────────────────────────────────────
  getPayrollRuns(params?: any): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/payroll/payroll-runs', params });
  }
  getMyPayslips(params?: any): Observable<any> {
    return this.rest.request({ method: 'GET', url: '/api/app/payroll/my-payslips', params });
  }

  // ── Reports ───────────────────────────────────────
  // getDashboardSummary(): Observable<any> {
  //   return this.rest.request({ method: 'GET', url: '/api/app/report/dashboard-summary' });
  // }
}
