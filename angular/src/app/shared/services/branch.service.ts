import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { BranchDto, CreateUpdateBranchDto, PagedResult } from '../api/models';

@Injectable({ providedIn: 'root' })
export class BranchService {
  constructor(private rest: RestService) {}

  getList(params?: { filter?: string; maxResultCount?: number }): Observable<PagedResult<BranchDto>> {
    return this.rest.request<void, PagedResult<BranchDto>>({ method: 'GET', url: '/api/app/branch', params: params as any });
  }
  getLookup(): Observable<BranchDto[]> {
    return this.rest.request<void, BranchDto[]>({ method: 'GET', url: '/api/app/branch/lookup' });
  }
  get(id: string): Observable<BranchDto> {
    return this.rest.request<void, BranchDto>({ method: 'GET', url: `/api/app/branch/${id}` });
  }
  create(body: CreateUpdateBranchDto): Observable<BranchDto> {
    return this.rest.request<CreateUpdateBranchDto, BranchDto>({ method: 'POST', url: '/api/app/branch', body });
  }
  update(id: string, body: CreateUpdateBranchDto): Observable<BranchDto> {
    return this.rest.request<CreateUpdateBranchDto, BranchDto>({ method: 'PUT', url: `/api/app/branch/${id}`, body });
  }
  delete(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/branch/${id}` });
  }
}
