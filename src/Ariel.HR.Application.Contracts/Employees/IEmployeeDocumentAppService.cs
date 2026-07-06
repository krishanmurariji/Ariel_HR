using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ariel.HR.Employees.Dtos;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Employees
{
    // ABP will auto-expose this as:
    //   GET  /api/app/employee-document/by-employee/{employeeId}
    //   POST /api/app/employee-document
    //   PUT  /api/app/employee-document/{id}
    //   DEL  /api/app/employee-document/{id}
    //   GET  /api/app/employee-document/{id}/file-content
    public interface IEmployeeDocumentAppService : IApplicationService
    {
        Task<List<EmployeeDocumentDto>> GetListByEmployeeAsync(Guid employeeId);
        Task<EmployeeDocumentDto> CreateAsync(CreateUpdateEmployeeDocumentDto input);
        Task<EmployeeDocumentDto> UpdateAsync(Guid id, CreateUpdateEmployeeDocumentDto input);
        Task DeleteAsync(Guid id);

        /// <summary>Fetches the stored file's bytes (base64-encoded) for download/preview.</summary>
        Task<EmployeeDocumentFileDto> GetFileContentAsync(Guid id);
    }
}
