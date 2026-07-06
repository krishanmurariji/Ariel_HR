using Volo.Abp.Settings;

namespace Ariel.HR.Settings;

public class HRSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(HRSettings.MySetting1));
    }
}
