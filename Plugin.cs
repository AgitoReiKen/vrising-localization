using System;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Localization.Core;
using Newtonsoft.Json.Linq;
using Localization.API;

namespace Localization;
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("com.agitoreiken.database", BepInDependency.DependencyFlags.HardDependency)] 
[BepInDependency("com.agitoreiken.chat", BepInDependency.DependencyFlags.HardDependency)] 
public class Plugin : BasePlugin
{
    public static Plugin Instance = null!;
    private Harmony _harmony;
    public ILocalizationAPI API = null!;
    public override void Load()
    {
        Instance = this;
        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} version {MyPluginInfo.PLUGIN_VERSION} is loading...");
      
        Console.OutputEncoding = Encoding.UTF8;

        API = new LocalizationAPI();
        API.RegisterPlugin(MyPluginInfo.PLUGIN_GUID, $"{Paths.ConfigPath}/{MyPluginInfo.PLUGIN_GUID}");
        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

    }

    public override bool Unload()
    {
        return true;
    } 
}
