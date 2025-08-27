using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Localization.API;
 
// public static class Localized
// {
//     public static string MessageId_A(ulong p) => Get(p);
//     public static string MessageId_B(ulong p) => Get(p);
//     
//     private static string Get(ulong platformId, [CallerMemberName] string key = "")
//     {
//         return LocalizationAPI.GetLocalizedString(platformId, MyPluginInfo.PLUGIN_GUID, key);
//     }
// }
 
public interface ILocalizationAPI
{
    public bool RegisterPlugin(string pluginId, string folderPath);
    public string GetLocalizedString(ulong platformId, string pluginId, string id);
    public string GetLocalizedString(string localeId, string pluginId, string id);
    public string GetLocalizedTimeSpan(ulong platformId, TimeSpan time);
    public string GetLocalizedTimeSpan(string localeId, TimeSpan time);
    
    public bool SetUserLocale(ulong platformId, string localeId);
    
    // If platformId is 0, returns default locale
    public string GetUserLocale(ulong platformId);

    public HashSet<string> GetRegisteredLocales();
    public string GetDefaultLocale();
    public HashSet<string>? GetLocaleAliases(string localeId);

}