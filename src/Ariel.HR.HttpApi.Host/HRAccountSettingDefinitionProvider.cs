using Volo.Abp.Settings;

namespace Ariel.HR;

/// <summary>
/// Employees are created by HR (they receive an invitation), so anonymous
/// self-registration is switched off by default. It can still be turned on
/// under Settings > Account by an administrator.
/// Lives in the Host project so it runs after the Account module's own definitions.
/// </summary>
public class HRAccountSettingDefinitionProvider : SettingDefinitionProvider
{
    // Volo.Abp.Account.Settings.AccountSettingNames.IsSelfRegistrationEnabled
    private const string IsSelfRegistrationEnabled = "Abp.Account.IsSelfRegistrationEnabled";

    public override void Define(ISettingDefinitionContext context)
    {
        var setting = context.GetOrNull(IsSelfRegistrationEnabled);
        if (setting != null)
        {
            setting.DefaultValue = false.ToString();
        }
    }
}
