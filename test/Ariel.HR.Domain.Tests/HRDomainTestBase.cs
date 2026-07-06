using Volo.Abp.Modularity;

namespace Ariel.HR;

/* Inherit from this class for your domain layer tests. */
public abstract class HRDomainTestBase<TStartupModule> : HRTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
