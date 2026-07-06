using Ariel.HR.Samples;
using Xunit;

namespace Ariel.HR.EntityFrameworkCore.Applications;

[Collection(HRTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<HREntityFrameworkCoreTestModule>
{

}
