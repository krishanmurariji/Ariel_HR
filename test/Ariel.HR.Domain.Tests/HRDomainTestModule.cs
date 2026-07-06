using Volo.Abp.Modularity;

namespace Ariel.HR;

[DependsOn(
    typeof(HRDomainModule),
    typeof(HRTestBaseModule)
)]
public class HRDomainTestModule : AbpModule
{

}
