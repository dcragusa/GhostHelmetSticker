using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using BBI.Unity.Game;
using Carbon.Localization.Core;

namespace GhostHelmetSticker;

[BepInPlugin("com.dcragusa.ghosthelmetsticker", "Ghost Helmet Sticker", "1.1.0")]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    private void Awake()
    {
        Logger = base.Logger;
        Logger.LogInfo("Ghost Helmet Sticker by dcragusa - https://github.com/dcragusa/GhostHelmetSticker");
        var harmony = new Harmony("com.dcragusa.ghosthelmetsticker");
        harmony.PatchAll();
        Logger.LogInfo("Plugin loaded!");
    }
}

[HarmonyPatch(typeof(StickerAsset), "AmountRequiredForSticker", MethodType.Getter)]
public class PatchStickerAmountGetter
{
    public static void Postfix(StickerAsset __instance, ref double __result)
    {
        if (__instance.name == "GhostShip_Helmet_StickerAsset")
        {
            __result = 2;
        }
    }
}

[HarmonyPatch(typeof(SingleLanguageCacheLocalizationDatabase), "TryFindEntry", [typeof(ulong), typeof(string)], [ArgumentType.Normal, ArgumentType.Ref])]
public class DatabaseLookupPatch
{
    public static void Postfix(bool __result, ulong id, ref string entry)
    {
        if (__result && id == 9692 && entry != null)
        {
            entry = entry.Replace("3", "2").Replace("4", "2");
        }
    }
}

[HarmonyPatch(typeof(StickerProgressService), "AwardRetroactiveStickers")]
public class PatchRetroactiveGhostHelmetSticker
{
    public static void Postfix()
    {
        var profile = PlayerProfileService.Instance?.Profile;
        if (profile?.StickerCollectionHistory == null)
            return;

        StickerAsset regularSticker = null;
        foreach (var sticker in profile.StickerCollectionHistory.Keys)
        {
            if (sticker != null && sticker.name == "GhostShip_Helmet_StickerAsset")
            {
                regularSticker = sticker;
                break;
            }
        }

        if (regularSticker == null || regularSticker.ShinySticker == null)
            return;

        if (!profile.StickerCollectionHistory.TryGetValue(regularSticker, out var regularData) ||
            !profile.StickerCollectionHistory.TryGetValue(regularSticker.ShinySticker, out var shinyData))
            return;

        double required = regularSticker.AmountRequiredForSticker;
        if (required <= 0)
            return;

        int expectedRegular = (int)(regularData.GetCount(regularSticker) / required);
        int alreadyEarned = regularData.CollectedStickerCount
            + (shinyData.CollectedStickerCount * regularSticker.UpgradeAmountRequired);

        int missing = expectedRegular - alreadyEarned;
        if (missing > 0)
        {
            Plugin.Logger?.LogInfo(string.Format(
                "Retroactively awarding {0} Ghost Helmet sticker(s) (helmets={1}, regular={2}, shiny={3}).",
                missing,
                regularData.GetCount(regularSticker),
                regularData.CollectedStickerCount,
                shinyData.CollectedStickerCount));
            regularData.AwardSticker(regularSticker, missing);
        }
    }
}
