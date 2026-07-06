import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { AttendanceDto, AttendanceSummaryDto, PagedResult, RegularizeAttendanceDto } from '../api/models';

@Injectable({ providedIn: 'root' })
export class AttendanceService {
  constructor(private rest: RestService) {}

  getList(params?: { fromDate?: string; toDate?: string; status?: string; maxResultCount?: number }): Observable<PagedResult<AttendanceDto>> {
    return this.rest.request<void, PagedResult<AttendanceDto>>({ method: 'GET', url: '/api/app/attendance', params: params as any });
  }
  getMonthlySummary(month: number, year: number): Observable<AttendanceSummaryDto> {
    return this.rest.request<void, AttendanceSummaryDto>({ method: 'GET', url: `/api/app/attendance/monthly-summary?month=${month}&year=${year}` });
  }
  checkIn(): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: '/api/app/attendance/check-in', body: {} });
  }
  checkOut(): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: '/api/app/attendance/check-out', body: {} });
  }
  regularize(id: string, body: RegularizeAttendanceDto): Observable<void> {
    return this.rest.request<RegularizeAttendanceDto, void>({ method: 'POST', url: `/api/app/attendance/${id}/regularize`, body });
  }
}
