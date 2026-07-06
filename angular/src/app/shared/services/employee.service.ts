import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import {
  EmployeeDto, CreateUpdateEmployeeDto, EmployeeListFilterDto,
  PagedResult, ConfirmProbationDto, StartNoticeDto, ExitEmployeeDto,
  EmployeeEducationDto, CreateUpdateEducationDto,
  EmployeeExperienceDto, CreateUpdateExperienceDto,
  EmployeeDocumentDto, CreateUpdateDocumentDto,
} from '../api/models';

@Injectable({ providedIn: 'root' })
export class EmployeeService {
  constructor(private rest: RestService) {}

  getList(params?: EmployeeListFilterDto): Observable<PagedResult<EmployeeDto>> {
    return this.rest.request<void, PagedResult<EmployeeDto>>({ method: 'GET', url: '/api/app/employee', params: params as any });
  }
  get(id: string): Observable<EmployeeDto> {
    return this.rest.request<void, EmployeeDto>({ method: 'GET', url: `/api/app/employee/${id}` });
  }
  create(body: CreateUpdateEmployeeDto): Observable<EmployeeDto> {
    return this.rest.request<CreateUpdateEmployeeDto, EmployeeDto>({ method: 'POST', url: '/api/app/employee', body });
  }
  update(id: string, body: CreateUpdateEmployeeDto): Observable<EmployeeDto> {
    return this.rest.request<CreateUpdateEmployeeDto, EmployeeDto>({ method: 'PUT', url: `/api/app/employee/${id}`, body });
  }
  delete(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/employee/${id}` });
  }
  confirmProbation(id: string, body: ConfirmProbationDto): Observable<void> {
    return this.rest.request<ConfirmProbationDto, void>({ method: 'PUT', url: `/api/app/employee/${id}/confirm-probation`, body });
  }
  startNotice(id: string, body: StartNoticeDto): Observable<void> {
    return this.rest.request<StartNoticeDto, void>({ method: 'PUT', url: `/api/app/employee/${id}/start-notice`, body });
  }
  exit(id: string, body: ExitEmployeeDto): Observable<void> {
    return this.rest.request<ExitEmployeeDto, void>({ method: 'PUT', url: `/api/app/employee/${id}/exit`, body });
  }
  getEducations(employeeId: string): Observable<EmployeeEducationDto[]> {
    return this.rest.request<void, EmployeeEducationDto[]>({ method: 'GET', url: `/api/app/employee-education/by-employee/${employeeId}` });
  }
  createEducation(body: CreateUpdateEducationDto): Observable<EmployeeEducationDto> {
    return this.rest.request<CreateUpdateEducationDto, EmployeeEducationDto>({ method: 'POST', url: '/api/app/employee-education', body });
  }
  updateEducation(id: string, body: CreateUpdateEducationDto): Observable<EmployeeEducationDto> {
    return this.rest.request<CreateUpdateEducationDto, EmployeeEducationDto>({ method: 'PUT', url: `/api/app/employee-education/${id}`, body });
  }
  deleteEducation(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/employee-education/${id}` });
  }
  getExperiences(employeeId: string): Observable<EmployeeExperienceDto[]> {
    return this.rest.request<void, EmployeeExperienceDto[]>({ method: 'GET', url: `/api/app/employee-experience/by-employee/${employeeId}` });
  }
  createExperience(body: CreateUpdateExperienceDto): Observable<EmployeeExperienceDto> {
    return this.rest.request<CreateUpdateExperienceDto, EmployeeExperienceDto>({ method: 'POST', url: '/api/app/employee-experience', body });
  }
  updateExperience(id: string, body: CreateUpdateExperienceDto): Observable<EmployeeExperienceDto> {
    return this.rest.request<CreateUpdateExperienceDto, EmployeeExperienceDto>({ method: 'PUT', url: `/api/app/employee-experience/${id}`, body });
  }
  deleteExperience(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/employee-experience/${id}` });
  }
  getDocuments(employeeId: string): Observable<EmployeeDocumentDto[]> {
    return this.rest.request<void, EmployeeDocumentDto[]>({ method: 'GET', url: `/api/app/employee-document/by-employee/${employeeId}` });
  }
  createDocument(body: CreateUpdateDocumentDto): Observable<EmployeeDocumentDto> {
    return this.rest.request<CreateUpdateDocumentDto, EmployeeDocumentDto>({ method: 'POST', url: '/api/app/employee-document', body });
  }
  updateDocument(id: string, body: CreateUpdateDocumentDto): Observable<EmployeeDocumentDto> {
    return this.rest.request<CreateUpdateDocumentDto, EmployeeDocumentDto>({ method: 'PUT', url: `/api/app/employee-document/${id}`, body });
  }
  deleteDocument(id: string): Observable<void> {
    return this.rest.request<void, void>({ method: 'DELETE', url: `/api/app/employee-document/${id}` });
  }
}
