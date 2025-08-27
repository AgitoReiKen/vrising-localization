using System.Runtime.CompilerServices;

namespace Localization.Resources;

public class Localized
{
    public static string Locales(ulong p) => Get(p);
    public static string LocaleNotFound(ulong p) => Get(p);
    public static string LocaleSet(ulong p) => Get(p);
    
    public static string Get(ulong platformId, [CallerMemberName] string key = "")
    {
        return Plugin.Instance.API.GetLocalizedString(platformId, MyPluginInfo.PLUGIN_GUID, key);
    }
}