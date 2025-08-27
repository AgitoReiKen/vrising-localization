using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Database.API;
using Il2CppSystem.Linq;
using Localization.Utils;
using Localization.API;
using Localization.Resources;
using Newtonsoft.Json.Linq;
using File = Il2CppSystem.IO.File;

namespace Localization.Core;

public class LocalizedStringRegistry
{
    public Dictionary<string, Dictionary<string, Dictionary<string, string>>> Strings = new();

    public void Set(string localeId, string pluginId, string key, string value)
    {
        if (!Strings.TryGetValue(localeId, out var perPluginStrings))
        {
            perPluginStrings = new();
            Strings[localeId] = perPluginStrings;
        }
        
        if (!perPluginStrings.TryGetValue(pluginId, out var strings))
        {
            strings = new();
            perPluginStrings[pluginId] = strings;
        }

        strings[key] = value;
    }

    public string Get(string localeId, string pluginId, string id)
    {
        if (!Strings.TryGetValue(localeId, out var perPluginStrings))
        {
            perPluginStrings = new();
            Strings[localeId] = perPluginStrings;
        }
        
        if (!perPluginStrings.TryGetValue(pluginId, out var strings))
        {
            strings = new();
            perPluginStrings[pluginId] = strings;
        }

        if (!strings.TryGetValue(id, out var str))
        {
            Log.Warning($"[{localeId}] [{pluginId}] String {id} is not localized");
            if (localeId != Plugin.Instance.API.GetDefaultLocale())
            {
                return Get(localeId, pluginId, id);
            }

            return id;
        }
        return str;
    }
}
 
public class LocalizationAPI : ILocalizationAPI
{
    public const string TableName = $"{MyPluginInfo.PLUGIN_NAME}";
    public Config Config;

    public LocalizedStringRegistry Registry;
    public Dictionary<ulong, string> UserLocales;
    public Dictionary<string, string> PluginRegistrationHistory;
    public LocalizationAPI()
    {
        Config = Core.Config.Load();
        Registry = new();
        UserLocales = new();
        PluginRegistrationHistory = new();
        try
        {
            using var con = GetDatabase();
            con.Open();
            using var q =
                con.Query(
                    $"CREATE TABLE IF NOT EXISTS {TableName} (PlatformId BIGINT PRIMARY KEY, LocaleId VARCHAR(8) NOT NULL);");
            q.ExecuteNonQuery();
        }
        catch (System.Exception)
        {
            Log.Error($"Couldn't connect to database or create \"{TableName}\" table");
            throw;
        }
    }
     
    public static string[] GetLocalizationPaths(string pluginId)
    {
        string[] paths =
        {
            $"{Paths.ConfigPath}/{pluginId}",
            $"{Paths.ConfigPath}/{pluginId}/Localization",
        };
        return paths;
    }
   
    private DbConnection GetDatabase()
    {
        return Database.Plugin.Instance.API.GetConnection(MyPluginInfo.PLUGIN_GUID);
    }

    public bool RegisterPlugin(string pluginId, string folderPath)
    {
        PluginRegistrationHistory[pluginId] = folderPath;
        if (folderPath.Last() == '\\' || folderPath.Last() == '/')
            folderPath.Remove(folderPath.Length - 1);
        bool hadErrors = false;
        foreach (var locale in Config.Locales)
        {
            string[] pathsToCheck = 
            {
                $"{folderPath}/localization-{locale.Key}.json",
                $"{folderPath}/{locale.Key}.json"
            }; 
            bool found = false;
            foreach (var path in pathsToCheck)
            {
                string? fileContents;
                try
                {
                    fileContents = System.IO.File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception)
                {
                    continue;
                }

                try
                {
                    JObject json = JObject.Parse(fileContents);

                    var props = json.Properties().ToArray();
                    for (int i = 0; i < props.Count; ++i)
                    {
                        var str = props[i];
                        var text = (string)str.Value;
                        var formatted = Chat.Plugin.Instance.API.ApplyCustomFormatting(text);
                        
                        Log.Debug($"[{locale.Key}] [{pluginId}] [{str.Name}] \"{text}\" formatted to \"{formatted}\"");
                        Registry.Set(locale.Key, pluginId, str.Name, formatted);
                    }

                    found = true;
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error($"Couldn't parse {path}");
                    Log.Error(ex.Message);
                }

            }

            if (found) continue;

            hadErrors = true;
            Log.Error($"Couldn't find localization files for plugin {pluginId}, locale {locale.Key}, at paths:");
            foreach (var path in pathsToCheck)
            {
                Log.Warning(path);
            }
        }

        return !hadErrors;
    }

    public string GetLocalizedString(ulong platformId, string pluginId, string id)
    {
        var locale = GetUserLocale(platformId);
        
        return Registry.Get(locale, pluginId, id);
    }

    public string GetLocalizedString(string localeId, string pluginId, string id)
    {
        return Registry.Get(localeId, pluginId, id);
    }

    public bool SetUserLocale(ulong platformId, string localeId)
    {
        UserLocales[platformId] = localeId;
        try
        {
            using var con = GetDatabase();
            con.Open();
            using var checkCmd = con.Query($"SELECT count(1) FROM {TableName} WHERE PlatformId=@p0", platformId);
            
            if (checkCmd.ExecuteScalar() is 0)
            {
                using var insertCmd = con.Query($"INSERT INTO {TableName} (PlatformId, LocaleId) VALUES(@p0, @p1)", platformId, localeId);
                insertCmd.ExecuteNonQuery();
            }
            else
            {
                using var updateCmd = con.Query($"UPDATE {TableName} SET LocaleId=@p1 WHERE PlatformId=@p0", platformId, localeId);
                updateCmd.ExecuteNonQuery();
            }
        }
        catch (System.Exception ex)
        {
            Log.Error($"Couldn't set user locale in database {platformId} - {localeId}");
            Log.Error(ex.Message);
        }

        return true;
    }

    public HashSet<string>? GetLocaleAliases(string localeId)
    {
        if (Config.Locales.TryGetValue(localeId, out var v))
        {
            return v;
        }

        return null;
    }

    public string GetUserLocale(ulong platformId)
    {
        if (platformId == 0)
        {
            return Config.DefaultLocale;
        }
        
        if (UserLocales.TryGetValue(platformId, out var locale))
        {
            return locale;
        }
        
        try
        {
            using var con = GetDatabase();
            con.Open();
            using var q = con.Query($"SELECT LocaleId FROM {TableName} WHERE PlatformId=@p0", platformId);
            using var r = q.ExecuteReader();
            if (r.HasRows && r.Read())
            {
                string localeId = r.GetString(r.GetOrdinal("LocaleId"));
                if (GetRegisteredLocales().Contains(localeId))
                {
                    return localeId;
                }
                Log.Warning($"User {platformId} had locale {localeId} set that is no longer present in config");
                SetUserLocale(platformId, Config.DefaultLocale);
            }
            else
            {
                SetUserLocale(platformId, Config.DefaultLocale);
            }
            con.Close();
        }
        catch (System.Exception ex)
        {
            Log.Error($"Couldn't get user locale from database {platformId}");
            Log.Error(ex.Message);
        }

        return Config.DefaultLocale;
    }

    public HashSet<string> GetRegisteredLocales()
    {
        return Config.Locales.Keys.ToHashSet();
    }

    public string GetDefaultLocale()
    {
        return Config.DefaultLocale;
    }

    public string GetLocalizedTimeSpan(ulong platformId, TimeSpan time)
    {
        var locale = GetUserLocale(platformId);
        return GetLocalizedTimeSpan(locale, time);
    }

    public string GetLocalizedTimeSpan(string localeId, TimeSpan time)
    {
        var dayStr = Registry.Get(localeId, MyPluginInfo.PLUGIN_GUID, "TimeSpan_Day");
        var hourStr = Registry.Get(localeId, MyPluginInfo.PLUGIN_GUID, "TimeSpan_Hour");
        var minuteStr = Registry.Get(localeId, MyPluginInfo.PLUGIN_GUID, "TimeSpan_Minute");
        var secondStr = Registry.Get(localeId, MyPluginInfo.PLUGIN_GUID, "TimeSpan_Second");
        var delimiter = Registry.Get(localeId, MyPluginInfo.PLUGIN_GUID, "TimeSpan_Delimiter");
        StringBuilder builder = new();
        dayStr = dayStr.Replace("{}", time.Days.ToString());
        hourStr = hourStr.Replace("{}", time.Hours.ToString());
        minuteStr = minuteStr.Replace("{}", time.Minutes.ToString());
        secondStr = secondStr.Replace("{}", time.Seconds.ToString());

        List<string> strings = new();
        
        if (time.Days != 0)
        {
            strings.Add(dayStr);
        }
        if (time.Hours != 0)
        {
            strings.Add(hourStr);
        }
        if (time.Minutes != 0)
        {
            strings.Add(minuteStr);
        }
        // 0 seconds is shown when something is gonna happen now
        if (time.Seconds != 0 || strings.Count == 0)
        {
            strings.Add(secondStr);
        }

        builder.AppendJoin(delimiter, strings);
        return builder.ToString();
    }
    
     
    
}