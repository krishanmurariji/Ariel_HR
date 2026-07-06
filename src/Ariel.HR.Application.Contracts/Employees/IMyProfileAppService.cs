using System.Threading.Tasks;
using Ariel.HR.Employees.Dtos;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Employees
{
    // ABP will auto-expose this as:
    //   GET /api/app/my-profile
    // Any authenticated user can call it — it only ever returns the caller's OWN data,
    // resolved via CurrentUser.Id, the same way EmployeeAppService.GetMyProfileAsync() does.
    public interface IMyProfileAppService : IApplicationService
    {
        Task<MyProfileDto> GetAsync();
    }
}
