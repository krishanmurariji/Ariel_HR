using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Payroll.Dtos;

namespace Ariel.HR.Payroll
{
    public interface IPayrollAppService : IApplicationService
    {
        // Payroll Runs
        Task<PagedResultDto<PayrollRunDto>> GetPayrollRunsAsync(PagedAndSortedResultRequestDto input);
        Task<PayrollRunDto> InitiatePayrollRunAsync(int month, int year);
        Task<PayrollRunDto> FinalizePayrollRunAsync(Guid id);

        // Payslips
        Task<List<PayslipDetailDto>> GetPayrollRunPayslipsAsync(Guid id);
        Task<PayslipDetailDto> UpdatePayslipAsync(Guid id, UpdatePayslipDto input);
        Task<PayslipDetailDto> VerifyPayslipAsync(Guid id);
        Task<PayslipDetailDto> UnverifyPayslipAsync(Guid id);

        // Employee self-service
        Task<List<PayslipDetailDto>> GetMyPayslipsAsync();

        // Salary Structures
        Task<List<SalaryStructureDto>> GetSalaryStructuresAsync();
        Task<SalaryStructureDto> CreateSalaryStructureAsync(CreateUpdateSalaryStructureDto input);
        Task<SalaryStructureDto> UpdateSalaryStructureAsync(Guid id, CreateUpdateSalaryStructureDto input);
        Task DeleteSalaryStructureAsync(Guid id);
    }
}
