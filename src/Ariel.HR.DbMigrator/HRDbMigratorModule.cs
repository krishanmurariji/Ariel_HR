using Ariel.HR.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace Ariel.HR.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(HREntityFrameworkCoreModule),
    typeof(HRApplicationContractsModule)
)]
public class HRDbMigratorModule : AbpModule
{
}
