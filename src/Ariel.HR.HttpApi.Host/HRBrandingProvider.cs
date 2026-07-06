using Microsoft.Extensions.Localization;
using Ariel.HR.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace Ariel.HR;

[Dependency(ReplaceServices = true)]
public class HRBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<ArielHRResource> _localizer;

    public HRBrandingProvider(IStringLocalizer<ArielHRResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
