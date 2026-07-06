using System;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Departments;
using Ariel.HR.Designations;
using Ariel.HR.Shifts;
using Ariel.HR.Holidays;
using Ariel.HR.Employees;

namespace Ariel.HR
{
    public class ArielHRDbDataSeeder : IDataSeedContributor, ITransientDependency
    {
        private readonly IRepository<Department, Guid> _departmentRepo;
        private readonly IRepository<Designation, Guid> _designationRepo;
        private readonly IRepository<Shift, Guid> _shiftRepo;
        private readonly IRepository<Holiday, Guid> _holidayRepo;

        public ArielHRDbDataSeeder(
            IRepository<Department, Guid> departmentRepo,
            IRepository<Designation, Guid> designationRepo,
            IRepository<Shift, Guid> shiftRepo,
            IRepository<Holiday, Guid> holidayRepo)
        {
            _departmentRepo = departmentRepo;
            _designationRepo = designationRepo;
            _shiftRepo = shiftRepo;
            _holidayRepo = holidayRepo;
        }

        public async Task SeedAsync(DataSeedContext context)
        {
            await SeedDepartmentsAsync();
            await SeedDesignationsAsync();
            await SeedShiftsAsync();
            await SeedHolidaysAsync();
        }

        private async Task SeedDepartmentsAsync()
        {
            if (await _departmentRepo.CountAsync() > 0) return;

            var departments = new[]
            {
                ("Engineering", "ENG"), ("Human Resources", "HR"),
                ("Finance", "FIN"), ("Sales", "SAL"),
                ("Marketing", "MKT"), ("Operations", "OPS"),
                ("Product", "PRD"), ("Legal", "LEG"), ("IT", "IT")
            };

            foreach (var (name, code) in departments)
            {
                await _departmentRepo.InsertAsync(
                    new Department(GuidGeneratorFactory.Create().Create(), name, code),
                    autoSave: true);
            }
        }

        private async Task SeedDesignationsAsync()
        {
            if (await _designationRepo.CountAsync() > 0) return;

            var designations = new[]
            {
                ("Intern", "INT", 1), ("Junior Software Engineer", "JSE", 2),
                ("Software Engineer", "SE", 3), ("Senior Software Engineer", "SSE", 4),
                ("Tech Lead", "TL", 5), ("Engineering Manager", "EM", 6),
                ("HR Executive", "HRE", 2), ("HR Manager", "HRM", 5),
                ("Finance Executive", "FE", 2), ("Finance Manager", "FM", 5),
                ("VP Engineering", "VPE", 8), ("CTO", "CTO", 9), ("CEO", "CEO", 10)
            };

            foreach (var (name, code, level) in designations)
            {
                await _designationRepo.InsertAsync(
                    new Designation(GuidGeneratorFactory.Create().Create(), name, code, level),
                    autoSave: true);
            }
        }

        private async Task SeedShiftsAsync()
        {
            if (await _shiftRepo.CountAsync() > 0) return;

            await _shiftRepo.InsertAsync(new Shift(
                GuidGeneratorFactory.Create().Create(), "General Shift", "GEN",
                new TimeSpan(9, 0, 0), new TimeSpan(18, 0, 0)), autoSave: true);

            await _shiftRepo.InsertAsync(new Shift(
                GuidGeneratorFactory.Create().Create(), "Morning Shift", "MOR",
                new TimeSpan(7, 0, 0), new TimeSpan(15, 0, 0)), autoSave: true);

            await _shiftRepo.InsertAsync(new Shift(
                GuidGeneratorFactory.Create().Create(), "Night Shift", "NGT",
                new TimeSpan(21, 0, 0), new TimeSpan(6, 0, 0)), autoSave: true);
        }

        private async Task SeedHolidaysAsync()
        {
            if (await _holidayRepo.CountAsync() > 0) return;
            int year = DateTime.Now.Year;

            var holidays = new[]
            {
                ($"New Year's Day", new DateTime(year, 1, 1)),
                ($"Republic Day", new DateTime(year, 1, 26)),
                ($"Holi", new DateTime(year, 3, 25)),
                ($"Good Friday", new DateTime(year, 4, 18)),
                ($"Independence Day", new DateTime(year, 8, 15)),
                ($"Gandhi Jayanti", new DateTime(year, 10, 2)),
                ($"Dussehra", new DateTime(year, 10, 12)),
                ($"Diwali", new DateTime(year, 10, 20)),
                ($"Christmas Day", new DateTime(year, 12, 25))
            };

            foreach (var (name, date) in holidays)
            {
                await _holidayRepo.InsertAsync(
                    new Holiday(GuidGeneratorFactory.Create().Create(), name, date),
                    autoSave: true);
            }
        }
    }
}
