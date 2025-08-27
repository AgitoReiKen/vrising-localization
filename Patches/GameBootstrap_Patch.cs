using HarmonyLib;
using ProjectM;

namespace Localization.Patches;


[HarmonyPatch(typeof(GameBootstrap), "Start")]
[HarmonyPriority(Priority.Low)]
public class GameBootstrap_Patch
{
    public static void Postfix()
    {
        var api = (Localization.Core.LocalizationAPI)Plugin.Instance.API;
    }
}