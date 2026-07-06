using Ariel.HR.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Ariel.HR.Controllers
{
    public abstract class ArielHRController : AbpControllerBase
    {
        protected ArielHRController()
        {
            LocalizationResource = typeof(ArielHRResource);
        }
    }
}
