using Ariel.HR.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Ariel.HR.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class HRController : AbpControllerBase
{
    protected HRController()
    {
        LocalizationResource = typeof(ArielHRResource);
    }
}
