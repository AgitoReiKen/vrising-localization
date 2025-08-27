using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Linq;
using BepInEx;
using Il2CppSystem.Linq;
using Localization.Utils;
namespace Localization.Core;
public class Config
{
    public Dictionary<string, HashSet<string>> Locales;
    public string DefaultLocale;
    public JObject? LocaleCommand;
    public JObject? ReloadCommand;
    public Config(JObject json)
    {
        Locales = new();
        if (json.TryGetValue("Locales", out var locales))
        {
            var props = locales.Cast<JObject>().Properties().ToArray();
            for (int i = 0; i < props.Count; ++i)
            {
                Locales[props[i].Name] = new HashSet<string>();
                
                var values = props[i].Value.Cast<JArray>().Values<string>().ToArray();
                for (int x = 0; x < values.Count; ++x)
                {
                    Locales[props[i].Name].Add(values[x]);
                }
            }
        }
        if (json.TryGetValue("Commands", out var commands))
        {
            if (commands.Cast<JObject>().TryGetValue("Locale", value: out var locale))
            {
                LocaleCommand = locale.Cast<JObject>();
            }
            if (commands.Cast<JObject>().TryGetValue("Reload", out var Reload))
            {
                ReloadCommand = Reload.Cast<JObject>();
            }
        }
        if (Locales.Count == 0)
        {
            throw new Exception("No Locales specified in config.json");
        }
        if (json.TryGetValue("DefaultLocale", out var defaultLocale))
        {
            DefaultLocale = (string)defaultLocale;
        }

        if (DefaultLocale == null || !Locales.ContainsKey(DefaultLocale))
        {
            var fallback = Locales.First().Key;
            DefaultLocale = fallback;

            if (Locales.Count > 1)
            {
                Log.Warning($"Default locale is not specified in config.json. Setting it to {DefaultLocale}");
            }
        }
        
    }
    
    public static Config Load()
    {
        var configPath = $"{Paths.ConfigPath}/{MyPluginInfo.PLUGIN_GUID}/config.json";
        string configText;
        try
        {
            configText = File.ReadAllText(configPath);
        }
        catch (Exception)
        {
            Log.Error($"Couldn't read config at {configPath}");
            throw;
        }

        JObject json;
        try
        {
            json = JObject.Parse(configText);
        }
        catch (Exception)
        {
            Log.Error("Couldn't parse config");
            throw;
        }

        return new Config(json);
    }
    
}