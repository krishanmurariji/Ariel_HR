using System.Threading.Tasks;

namespace Ariel.HR.Data;

public interface IHRDbSchemaMigrator
{
    Task MigrateAsync();
}
