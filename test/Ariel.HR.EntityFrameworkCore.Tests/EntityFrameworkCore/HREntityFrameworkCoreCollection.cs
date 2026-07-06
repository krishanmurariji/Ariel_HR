using Xunit;

namespace Ariel.HR.EntityFrameworkCore;

[CollectionDefinition(HRTestConsts.CollectionDefinitionName)]
public class HREntityFrameworkCoreCollection : ICollectionFixture<HREntityFrameworkCoreFixture>
{

}
