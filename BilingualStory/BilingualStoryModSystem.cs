using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Client;

namespace BilingualStory;

public sealed class BilingualStoryConfig
{
    public string SecondaryLanguage { get; set; } = "pl";
    public string Separator { get; set; } = " [";
    public string ClosingSeparator { get; set; } = "]";
    public bool ShowMissingTranslationMarker { get; set; } = true;
    public string MissingTranslationMarker { get; set; } = "_";
}

public sealed class BilingualStoryModSystem : ModSystem
{
    internal const string HarmonyId = "bilingualstory.names";
    internal static BilingualStoryConfig Config { get; private set; } = new();
    internal static ILogger Logger { get; private set; } = null!;

    private Harmony? harmony;

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        Logger = api.Logger;

        try
        {
            Config = api.LoadModConfig<BilingualStoryConfig>("bilingualstory.json") ?? new();
        }
        catch (Exception exception)
        {
            Config = new();
            Logger.Error("BilingualStory: could not load configuration, using defaults.");
            Logger.Error(exception);
        }

        if (string.IsNullOrWhiteSpace(Config.SecondaryLanguage)
            || string.Equals(Config.SecondaryLanguage, Lang.CurrentLocale, StringComparison.OrdinalIgnoreCase))
        {
            Logger.Event("BilingualStory: secondary language is disabled because it matches the primary language.");
            return;
        }

        try
        {
            Lang.LoadLanguage(api.Logger, api.Assets, Config.SecondaryLanguage, false);

            if (!Lang.AvailableLanguages.ContainsKey(Config.SecondaryLanguage))
            {
                Logger.Warning("BilingualStory: language '{0}' is not available.", Config.SecondaryLanguage);
                return;
            }

            api.StoreModConfig(Config, "bilingualstory.json");
            harmony = new Harmony(HarmonyId);
            harmony.PatchAll(typeof(BilingualStoryModSystem).Assembly);
            Logger.Event("BilingualStory: bilingual names enabled for '{0}'.", Config.SecondaryLanguage);
        }
        catch (Exception exception)
        {
            Logger.Error("BilingualStory: failed to load the secondary language or Harmony patches.");
            Logger.Error(exception);
        }
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(HarmonyId);
        base.Dispose();
    }

    internal static string? Translate(string key)
    {
        if (string.IsNullOrWhiteSpace(key)
            || string.IsNullOrWhiteSpace(Config.SecondaryLanguage)
            || !Lang.AvailableLanguages.TryGetValue(Config.SecondaryLanguage, out ITranslationService? service))
        {
            return null;
        }

        var translated = service.GetMatchingIfExists(key);
        return string.IsNullOrWhiteSpace(translated) || string.Equals(translated, key, StringComparison.Ordinal)
            ? null
            : translated;
    }

    internal static void AppendTranslation(ref string result, string? translation)
    {
        if (string.IsNullOrWhiteSpace(result)
            || string.Equals(result, translation, StringComparison.Ordinal)
            || (!string.IsNullOrWhiteSpace(translation) && result.Contains(translation, StringComparison.Ordinal)))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(translation))
        {
            if (Config.ShowMissingTranslationMarker && !string.IsNullOrEmpty(Config.MissingTranslationMarker))
            {
                result += Config.Separator + Config.MissingTranslationMarker + Config.ClosingSeparator;
            }
            return;
        }

        result += Config.Separator + translation + Config.ClosingSeparator;
    }
}

[HarmonyPatch(typeof(CollectibleObject), nameof(CollectibleObject.GetHeldItemName))]
internal static class CollectibleNamePatch
{
    [HarmonyPostfix]
    private static void Postfix(CollectibleObject __instance, ref string __result)
    {
        if (__instance.Code == null) return;

        string type = __instance.ItemClass == EnumItemClass.Block ? "block" : "item";
        string key = $"{__instance.Code.Domain}:{type}-{__instance.Code.Path}";
        BilingualStoryModSystem.AppendTranslation(ref __result, BilingualStoryModSystem.Translate(key));
    }
}

[HarmonyPatch(typeof(Entity), nameof(Entity.GetName))]
internal static class EntityNamePatch
{
    [HarmonyPostfix]
    private static void Postfix(Entity __instance, ref string __result)
    {
        if (__instance.Code == null) return;

        string creatureType = __instance.Alive ? "item-creature-" : "item-dead-creature-";
        string key = $"{__instance.Code.Domain}:{creatureType}{__instance.Code.Path}";
        BilingualStoryModSystem.AppendTranslation(ref __result, BilingualStoryModSystem.Translate(key));
    }
}

[HarmonyPatch(typeof(Entity), nameof(Entity.GetPrefixAndCreatureName))]
internal static class EntityPrefixNamePatch
{
    [HarmonyPostfix]
    private static void Postfix(Entity __instance, string? languageCode, ref string __result)
    {
        if (__instance.Code == null
            || string.Equals(languageCode, BilingualStoryModSystem.Config.SecondaryLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string key = $"{__instance.Code.Domain}:prefixandcreature-{__instance.Code.Path}";
        BilingualStoryModSystem.AppendTranslation(ref __result, BilingualStoryModSystem.Translate(key));
    }
}
