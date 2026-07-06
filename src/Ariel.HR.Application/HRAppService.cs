using Ariel.HR.Localization;
using Volo.Abp.Application.Services;

namespace Ariel.HR;

/* Inherit your application services from this class.
 */
public abstract class HRAppService : ApplicationService
{
    protected HRAppService()
    {
        LocalizationResource = typeof(ArielHRResource);
    }
}
