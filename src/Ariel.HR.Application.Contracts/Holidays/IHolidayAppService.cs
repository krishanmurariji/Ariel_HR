using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Holidays.Dtos;

namespace Ariel.HR.Holidays
{
    public interface IHolidayAppService : IApplicationService
    {
        Task<PagedResultDto<HolidayDto>> GetListAsync(HolidayFilterDto input);
        Task<HolidayDto> GetAsync(Guid id);
        Task<HolidayDto> CreateAsync(CreateHolidayDto input);
        Task<System.Collections.Generic.List<HolidayDto>> BulkCreateAsync(BulkCreateHolidayDto input);
        Task<HolidayDto> UpdateAsync(Guid id, UpdateHolidayDto input);
        Task UpdateIsActiveAsync(Guid id, UpdateHolidayIsActiveDto input);
        Task DeleteAsync(Guid id);
    }
}
