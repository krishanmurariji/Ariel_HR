using System;
using System.Threading.Tasks;
using Ariel.HR.Attendance.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Attendance
{
    public interface IRegularizationRequestAppService : IApplicationService
    {
        Task<RegularizationRequestDto> CreateAsync(CreateRegularizationRequestDto input);
        Task<RegularizationRequestDto> UpdateAsync(Guid id, UpdateRegularizationRequestDto input);
        Task<PagedResultDto<RegularizationRequestDto>> GetListAsync(RegularizationRequestFilterDto input);
        Task<RegularizationRequestDto> ApproveAsync(Guid id, ReviewRegularizationRequestDto input);
        Task<RegularizationRequestDto> RejectAsync(Guid id, ReviewRegularizationRequestDto input);
    }
}
