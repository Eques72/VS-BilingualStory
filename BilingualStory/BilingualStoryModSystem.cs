using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Client;
using System.Collections.Generic;
using System.Linq;

namespace BilingualStory;

readonly public struct LanguageValues {
    public const string Off = "off";
    public static readonly Dictionary<string, string> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = "English",
        ["ar"] = "Arabic",
        ["be"] = "Беларуская",
        ["bg"] = "български",
        ["cs"] = "Čech",
        ["da"] = "Dansk",
        ["nl"] = "Nederlands",
        ["fi"] = "Viimeistely",
        ["fr"] = "Français",
        ["de"] = "Deutsch",
        ["hu"] = "Magyar",
        ["eo"] = "Esperanto",
        ["is"] = "Íslenska",
        ["it"] = "Italiano",
        ["ja"] = "Japanese",
        ["ko"] = "Korean",
        ["lt"] = "Lietuvių",
        ["no"] = "Norsk",
        ["pl"] = "Polski",
        ["pt-pt"] = "Português",
        ["pt-br"] = "Português, brasileira",
        ["ru"] = "Русский",
        ["sr"] = "Српски",
        ["es-es"] = "Español",
        ["es-419"] = "Español, latinoamerica",
        ["sk"] = "Slovensky",
        ["sv-se"] = "Svenska",
        ["th"] = "Thai",
        ["tr"] = "Türkçe",
        ["uk"] = "Українська",
        ["vi"] = "Tiếng Việt",
        ["zh-cn"] = "Chinese Simplified",
        ["zh-tw"] = "Chinese Traditional",
    };

    public static readonly string[] Codes = new[] { Off }.Concat(Languages.Keys).ToArray();
    public static readonly string[] Names = new[] { "None" }.Concat(Languages.Values).ToArray();
}

public sealed class BilingualStoryConfig
{
    public string SecondaryLanguage { get; set; } = "en";
    public string Separator { get; set; } = " [";
    public string ClosingSeparator { get; set; } = "]";
    public bool ShowMissingTranslationMarker { get; set; } = true;
    public string MissingTranslationMarker { get; set; } = "_";
    // Soft limit: the minimum retained text and ellipsis can make the final name exceed it.
    public int? CharacterLimit { get; set; } = null;
}

public sealed class BilingualStoryModSystem : ModSystem
{
    internal const string HarmonyId = "bilingualstory.names";
    internal static BilingualStoryConfig Config { get; private set; } = new();
    internal static ILogger Logger { get; private set; } = null!;
    private ICoreClientAPI? clientApi;

    private Harmony? harmony;
    private BilingualStorySettingsDialog? settingsDialog;
    internal static string LastUsedSecondaryLanguage = "";
    private const int CHARACTER_MINIMUM_LEN = 45;
    private const int TRANLATION_MINIMUM_LEN = 5;

    public override void StartClientSide(ICoreClientAPI api)
    {
        //TO DO - observe SecondaryLanguage with LastUsedSecondaryLanguage

        base.StartClientSide(api);
        clientApi = api;
        Logger = api.Logger;
        api.Event.LevelFinalize += () => api.ShowChatMessage($"BilingualStory: {GetSettingsStatus()}");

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

        NormalizeConfiguration();

        settingsDialog = new BilingualStorySettingsDialog(api, Config, (language) => SaveConfiguration(api, language));
        api.Gui.RegisterDialog(settingsDialog);
        api.ChatCommands.Create("bilingual")
            .WithDescription("Open BilingualStory settings")
            .RequiresPlayer()
            .HandleWith(OnSettingsCommand);
        api.ChatCommands.Create("bilingualtoggle")
            .WithDescription("Toggle BilingualStory on and off")
            .RequiresPlayer()
            .HandleWith(OnToggleCommand);


        if (string.IsNullOrWhiteSpace(Config.SecondaryLanguage)
            || IsOff()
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

            LastUsedSecondaryLanguage = IsOff() ? "" : Config.SecondaryLanguage;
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

    internal static void SaveConfiguration(ICoreClientAPI api, string secondaryLanguage)
    {
        if(!string.Equals(secondaryLanguage, LanguageValues.Off, StringComparison.OrdinalIgnoreCase))
            LastUsedSecondaryLanguage = secondaryLanguage;
        Config.SecondaryLanguage = secondaryLanguage;
        api.StoreModConfig(Config, "bilingualstory.json");
        Logger.Event("BilingualStory: settings saved. Changes will apply after restarting the game.");
        api.ShowChatMessage($"BilingualStory: {GetSettingsStatus()} Full changes may apply only after restarting the game.");
    }

    private static string GetSettingsStatus()
    {
        string mainLanguage = LanguageValues.Languages.TryGetValue(
            Lang.CurrentLocale,
            out string? mainLanguageName)
                ? mainLanguageName
                : Lang.CurrentLocale;
        string secondaryLanguage = IsOff()
            || string.IsNullOrWhiteSpace(Config.SecondaryLanguage)
            || string.Equals(Config.SecondaryLanguage, mainLanguage, StringComparison.OrdinalIgnoreCase)
                ? "Off"
                : LanguageValues.Languages.TryGetValue(Config.SecondaryLanguage, out string? languageName)
                    ? languageName
                    : Config.SecondaryLanguage;

        return $"Main language: {mainLanguage}; Secondary language: {secondaryLanguage}.";
    }

    private static void NormalizeConfiguration()
    {
        if (Config.CharacterLimit.HasValue && Config.CharacterLimit.Value < CHARACTER_MINIMUM_LEN)
            Config.CharacterLimit = null;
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

        if (Config.CharacterLimit is int characterLimit)
            TrimTranslation(result.Length, ref translation, characterLimit);
        
        result += Config.Separator + translation + Config.ClosingSeparator;
    }

    internal static void TrimTranslation(int result_len, ref string translation, int characterLimit)
    {
        // Intentionally a soft limit: the minimum translation length and ellipsis may exceed it.
        int fullLength = result_len
            + Config.Separator.Length
            + translation.Length
            + Config.ClosingSeparator.Length;
        if(fullLength > characterLimit)
        {
            int availableCharacters = characterLimit - result_len - Config.Separator.Length - Config.ClosingSeparator.Length - 3;
            int charactersToKeep = Math.Min(Math.Max(TRANLATION_MINIMUM_LEN, availableCharacters), translation.Length);
            translation = translation[..charactersToKeep] + "...";
        }
    }

    private TextCommandResult OnSettingsCommand(TextCommandCallingArgs args)
    {
        settingsDialog?.TryOpen();
        return TextCommandResult.Success();
    }

    private TextCommandResult OnToggleCommand(TextCommandCallingArgs args)
    {
        if(IsOff()) {
            Config.SecondaryLanguage = String.IsNullOrEmpty(LastUsedSecondaryLanguage) ? "en" : LastUsedSecondaryLanguage; 
            clientApi?.StoreModConfig(Config, "bilingualstory.json");
        }
        else  {
            LastUsedSecondaryLanguage = Config.SecondaryLanguage;
            Config.SecondaryLanguage = LanguageValues.Off;
            clientApi?.StoreModConfig(Config, "bilingualstory.json");
        }      
        if (clientApi != null)
            clientApi.ShowChatMessage($"BilingualStory: {GetSettingsStatus()} Full changes may apply only after restarting the game.");
        return TextCommandResult.Success();
    }

    internal static bool IsOff()
    {
        return string.Equals(Config.SecondaryLanguage, LanguageValues.Off, StringComparison.OrdinalIgnoreCase);
    }
}

[HarmonyPatch(typeof(CollectibleObject), nameof(CollectibleObject.GetHeldItemName))]
internal static class CollectibleNamePatch
{
    [HarmonyPostfix]
    private static void Postfix(CollectibleObject __instance, ref string __result)
    {
        if (__instance.Code == null || BilingualStoryModSystem.IsOff()) return;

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
        if (__instance.Code == null || BilingualStoryModSystem.IsOff()) return;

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
        if (__instance.Code == null || BilingualStoryModSystem.IsOff()
            || string.Equals(languageCode, BilingualStoryModSystem.Config.SecondaryLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string key = $"{__instance.Code.Domain}:prefixandcreature-{__instance.Code.Path}";
        BilingualStoryModSystem.AppendTranslation(ref __result, BilingualStoryModSystem.Translate(key));
    }
}
