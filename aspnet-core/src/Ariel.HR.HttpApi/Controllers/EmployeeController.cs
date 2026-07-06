using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Ariel.HR.Employees;
using Ariel.HR.Employees.Dtos;

namespace Ariel.HR.Controllers
{
    [RemoteService]
    [Area("app")]
    [Route("api/app/employees")]
    public class EmployeeController : ArielHRController, IEmployeeAppService
    {
        private readonly IEmployeeAppService _employeeAppService;

        public EmployeeController(IEmployeeAppService employeeAppService)
        {
            _employeeAppService = employeeAppService;
        }

        [HttpGet]
        public Task<PagedResultDto<EmployeeDto>> GetListAsync(EmployeeListFilterDto input)
            => _employeeAppService.GetListAsync(input);

        [HttpGet("{id}")]
        public Task<EmployeeDto> GetAsync(Guid id)
            => _employeeAppService.GetAsync(id);

        [HttpPost]
        public Task<EmployeeDto> CreateAsync(CreateUpdateEmployeeDto input)
            => _employeeAppService.CreateAsync(input);

        [HttpPut("{id}")]
        public Task<EmployeeDto> UpdateAsync(Guid id, CreateUpdateEmployeeDto input)
            => _employeeAppService.UpdateAsync(id, input);

        [HttpDelete("{id}")]
        public Task DeleteAsync(Guid id)
            => _employeeAppService.DeleteAsync(id);
    }
}
