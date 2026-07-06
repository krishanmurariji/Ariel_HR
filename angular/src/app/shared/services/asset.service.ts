import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { AssetDto, CreateUpdateAssetDto, AssignAssetDto, PagedResult } from '../api/models';

@Injectable({ providedIn: 'root' })
export class AssetService {
  constructor(private rest: RestService) {}

  getList(params?: { filter?: string; employeeId?: string; category?: string; status?: string; maxResultCount?: number }): Observable<PagedResult<AssetDto>> {
    return this.rest.request<void, PagedResult<AssetDto>>({ method: 'GET', url: '/api/app/asset', params: params as any });
  }
  get(id: string): Observable<AssetDto> {
    return this.rest.request<void, AssetDto>({ method: 'GET', url: `/api/app/asset/${id}` });
  }
  create(body: CreateUpdateAssetDto): Observable<AssetDto> {
    return this.rest.request<CreateUpdateAssetDto, AssetDto>({ method: 'POST', url: '/api/app/asset', body });
  }
  update(id: string, body: CreateUpdateAssetDto): Observable<AssetDto> {
    return this.rest.request<CreateUpdateAssetDto, AssetDto>({ method: 'PUT', url: `/api/app/asset/${id}`, body });
  }
  delete(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/asset/${id}` });
  }
  assign(id: string, body: AssignAssetDto): Observable<void> {
    return this.rest.request<AssignAssetDto, void>({ method: 'POST', url: `/api/app/asset/${id}/assign`, body });
  }
  returnAsset(id: string): Observable<void> {
    return this.rest.request<any, void>({ method: 'POST', url: `/api/app/asset/${id}/return`, body: {} });
  }
}
