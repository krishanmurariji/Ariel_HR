using Volo.Abp.Modularity;

namespace Ariel.HR;

[DependsOn(
    typeof(HRApplicationModule),
    typeof(HRDomainTestModule)
)]
public class HRApplicationTestModule : AbpModule
{

}
