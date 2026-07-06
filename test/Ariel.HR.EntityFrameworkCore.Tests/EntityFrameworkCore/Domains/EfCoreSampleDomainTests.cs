using Ariel.HR.Samples;
using Xunit;

namespace Ariel.HR.EntityFrameworkCore.Domains;

[Collection(HRTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<HREntityFrameworkCoreTestModule>
{

}
