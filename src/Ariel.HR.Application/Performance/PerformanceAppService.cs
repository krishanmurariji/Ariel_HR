using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Performance.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Performance
{
    [Authorize(ArielHRPermissions.Recruitment.Employees.Default)]
    public class PerformanceAppService : ApplicationService, IPerformanceAppService
    {
        private readonly IRepository<PerformanceGoal, Guid> _goalRepo;
        private readonly IRepository<Appraisal, Guid> _appraisalRepo;

        // Sent as text by the client; an empty or unknown value used to crash Enum.Parse (HTTP 500).
        private static Rating ParseRating(string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Enum.TryParse<Rating>(value, true, out var parsed) || !Enum.IsDefined(parsed))
                throw new Volo.Abp.UserFriendlyException("Please choose a valid rating.", "ArielHR:InvalidRating");
            return parsed;
        }

        public PerformanceAppService(
            IRepository<PerformanceGoal, Guid> goalRepo,
            IRepository<Appraisal, Guid> appraisalRepo)
        {
            _goalRepo = goalRepo;
            _appraisalRepo = appraisalRepo;
        }

        public async Task<List<PerformanceGoalDto>> GetMyGoalsAsync(int? year, int? quarter)
        {
            var employeeId = CurrentUser.Id.Value;
            var goals = await _goalRepo.GetListAsync(g => g.EmployeeId == employeeId
                && (!year.HasValue || g.Year == year)
                && (!quarter.HasValue || g.Quarter == quarter));
            return goals.OrderBy(g => g.DueDate).Select(MapGoalToDto).ToList();
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task<PerformanceGoalDto> CreateGoalAsync(CreateUpdateGoalDto input)
        {
            var goal = new PerformanceGoal(GuidGenerator.Create(), CurrentUser.Id.Value,
                input.Title, input.StartDate, input.DueDate, CurrentTenant.Id);
            goal.Description = input.Description;
            goal.Category = input.Category;
            goal.Weightage = input.Weightage > 0 ? input.Weightage : 100;
            goal.KPI = input.KPI;
            goal.TargetValue = input.TargetValue;
            goal.Year = input.Year;
            goal.Quarter = input.Quarter;
            await _goalRepo.InsertAsync(goal, autoSave: true);
            return MapGoalToDto(goal);
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task<PerformanceGoalDto> UpdateGoalAsync(Guid id, CreateUpdateGoalDto input)
        {
            var goal = await _goalRepo.GetAsync(id);
            goal.Title = input.Title;
            goal.Description = input.Description;
            goal.Category = input.Category;
            goal.Weightage = input.Weightage;
            goal.DueDate = input.DueDate;
            goal.KPI = input.KPI;
            goal.TargetValue = input.TargetValue;
            await _goalRepo.UpdateAsync(goal, autoSave: true);
            return MapGoalToDto(goal);
        }

        public async Task UpdateProgressAsync(Guid id, UpdateGoalProgressDto input)
        {
            var goal = await _goalRepo.GetAsync(id);
            goal.UpdateProgress(input.ProgressPercent);
            goal.AchievedValue = input.AchievedValue;
            await _goalRepo.UpdateAsync(goal, autoSave: true);
        }

        public async Task<AppraisalDto> GetMyAppraisalAsync(int year, string period)
        {
            var employeeId = CurrentUser.Id.Value;
            var appraisal = await _appraisalRepo.FirstOrDefaultAsync(
                a => a.EmployeeId == employeeId && a.Year == year && a.Period == period);
            return appraisal == null ? null : MapAppraisalToDto(appraisal);
        }

        public async Task<PagedResultDto<AppraisalDto>> GetTeamAppraisalsAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _appraisalRepo.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(a => a.Year)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<AppraisalDto>(total, items.Select(MapAppraisalToDto).ToList());
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task<AppraisalDto> CreateAppraisalAsync(CreateAppraisalDto input)
        {
            var appraisal = new Appraisal(GuidGenerator.Create(), input.EmployeeId,
                $"{input.Year} {input.Period}", input.Year, input.Period, CurrentTenant.Id);
            await _appraisalRepo.InsertAsync(appraisal, autoSave: true);
            return MapAppraisalToDto(appraisal);
        }

        public async Task<AppraisalDto> SubmitSelfAppraisalAsync(Guid id, SubmitAppraisalDto input)
        {
            var appraisal = await _appraisalRepo.GetAsync(id);
            //appraisal.EmployeeSelfRating = input.EmployeeSelfRating;
            //appraisal.EmployeeComments = input.EmployeeComments;
            appraisal.Status = AppraisalStatus.Submitted;
            await _appraisalRepo.UpdateAsync(appraisal, autoSave: true);
            return MapAppraisalToDto(appraisal);
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task<AppraisalDto> ReviewAppraisalAsync(Guid id, ReviewAppraisalDto input)
        {
            var appraisal = await _appraisalRepo.GetAsync(id);
            appraisal.ManagerRating = ParseRating(input.ManagerRating);
            appraisal.FinalRating = ParseRating(input.FinalRating);
            appraisal.ManagerComments = input.ManagerComments;
            //appraisal.SalaryHikePercent = input.SalaryHikePercent;
            appraisal.Status = AppraisalStatus.Reviewed;
            appraisal.ReviewedAt = DateTime.Now;
            await _appraisalRepo.UpdateAsync(appraisal, autoSave: true);
            return MapAppraisalToDto(appraisal);
        }

        private static PerformanceGoalDto MapGoalToDto(PerformanceGoal g) => new()
        {
            Id = g.Id, EmployeeId = g.EmployeeId, Title = g.Title,
            Description = g.Description, Category = g.Category, Weightage = g.Weightage,
            StartDate = g.StartDate, DueDate = g.DueDate, Status = g.Status.ToString(),
            ProgressPercent = g.ProgressPercent, KPI = g.KPI,
            TargetValue = g.TargetValue, AchievedValue = g.AchievedValue,
            Year = g.Year, Quarter = g.Quarter,
            CreationTime = g.CreationTime, CreatorId = g.CreatorId
        };

        private static AppraisalDto MapAppraisalToDto(Appraisal a) => new()
        {
            Id = a.Id, EmployeeId = a.EmployeeId, Year = a.Year, Period = a.Period,
            Status = a.Status.ToString(),
            EmployeeSelfRating = a.SelfRating?.ToString(),
            ManagerRating = a.ManagerRating?.ToString(),
            FinalRating = a.FinalRating?.ToString(),
            SalaryHikePercent = a.IncrementPercent,
            ManagerComments = a.ManagerComments, EmployeeComments = a.SelfComments,
            ReviewedAt = a.ReviewedAt, CreationTime = a.CreationTime, CreatorId = a.CreatorId
        };
    }
}
