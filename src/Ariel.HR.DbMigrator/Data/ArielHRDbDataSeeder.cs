using Ariel.HR.Holidays;
using Ariel.HR.Shifts;
using System;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace Ariel.HR
{
    public class ArielHRDbDataSeeder : IDataSeedContributor, ITransientDependency
    {
        private readonly IRepository<Shift, Guid> _shiftRepo;
        private readonly IRepository<Holiday, Guid> _holidayRepo;
        private readonly IGuidGenerator _guidGenerator;

        public ArielHRDbDataSeeder(
            IRepository<Shift, Guid> shiftRepo,
            IRepository<Holiday, Guid> holidayRepo,
            IGuidGenerator guidGenerator)
        {
            _shiftRepo = shiftRepo;
            _holidayRepo = holidayRepo;
            _guidGenerator = guidGenerator;
        }

        public async Task SeedAsync(DataSeedContext context)
        {
            await SeedShiftsAsync(context.TenantId);
            //await SeedHolidaysAsync(context.TenantId);
        }

        private async Task SeedShiftsAsync(Guid? tenantId)
        {
            if (await _shiftRepo.CountAsync() > 0) return;

            await _shiftRepo.InsertAsync(new Shift(
                _guidGenerator.Create(), "General Shift", "GEN",
                new TimeSpan(9, 0, 0), new TimeSpan(18, 0, 0), tenantId), autoSave: true);

            await _shiftRepo.InsertAsync(new Shift(
                _guidGenerator.Create(), "Morning Shift", "MOR",
                new TimeSpan(7, 0, 0), new TimeSpan(15, 0, 0), tenantId), autoSave: true);

            await _shiftRepo.InsertAsync(new Shift(
                _guidGenerator.Create(), "Night Shift", "NGT",
                new TimeSpan(21, 0, 0), new TimeSpan(6, 0, 0), tenantId), autoSave: true);
        }

        private async Task SeedHolidaysAsync(Guid? tenantId)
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
                    new Holiday(_guidGenerator.Create(), name, date, tenantId: tenantId),
                    autoSave: true);
            }
        }
    }
}
