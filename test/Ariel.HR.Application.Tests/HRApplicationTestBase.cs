using Volo.Abp.Modularity;

namespace Ariel.HR;

public abstract class HRApplicationTestBase<TStartupModule> : HRTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
