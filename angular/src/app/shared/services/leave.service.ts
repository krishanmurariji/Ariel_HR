import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { LeaveDto, ApplyLeaveDto, LeaveBalanceDto, ApproveRejectLeaveDto, PagedResult } from '../api/models';

@Injectable({ providedIn: 'root' })
export class LeaveService {
  constructor(private rest: RestService) {}

  getMyLeaves(params?: { maxResultCount?: number }): Observable<PagedResult<LeaveDto>> {
    return this.rest.request<void, PagedResult<LeaveDto>>({ method: 'GET', url: '/api/app/leave/my-leaves', params: params as any });
  }
  getMyBalances(): Observable<LeaveBalanceDto[]> {
    return this.rest.request<void, LeaveBalanceDto[]>({ method: 'GET', url: '/api/app/leave/my-balances' });
  }
  getPendingLeaves(params?: { maxResultCount?: number }): Observable<PagedResult<LeaveDto>> {
    return this.rest.request<void, PagedResult<LeaveDto>>({ method: 'GET', url: '/api/app/leave/pending-leaves', params: params as any });
  }
  apply(body: ApplyLeaveDto): Observable<LeaveDto> {
    return this.rest.request<ApplyLeaveDto, LeaveDto>({ method: 'POST', url: '/api/app/leave/apply', body });
  }
  cancel(id: string): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: `/api/app/leave/${id}/cancel`, body: {} });
  }
  approveReject(id: string, body: ApproveRejectLeaveDto): Observable<void> {
    return this.rest.request<ApproveRejectLeaveDto, void>({ method: 'POST', url: `/api/app/leave/${id}/approve-reject`, body });
  }
}
