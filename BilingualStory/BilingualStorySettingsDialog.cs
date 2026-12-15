using System;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BilingualStory;

internal sealed class BilingualStorySettingsDialog : GuiDialog
{
    private static readonly string[] LanguageValues = { "off", "pl", "fr", "gb" };
    private static readonly string[] LanguageNames = { "OFF", "Polski (pl)", "Français (fr)", "English (gb)" };

    private readonly Action<string> saveSettings;
    private string selectedLanguage;

    public override bool UnregisterOnClose => false;
    public override string ToggleKeyCombinationCode => null!;

    public BilingualStorySettingsDialog(ICoreClientAPI capi, BilingualStoryConfig config, Action<string> saveSettings)
        : base(capi)
    {
        this.saveSettings = saveSettings;
        selectedLanguage = NormalizeLanguage(config.SecondaryLanguage);
        Compose();
    }

    private static string NormalizeLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return "off";

        foreach (string value in LanguageValues)
        {
            if (string.Equals(value, language, StringComparison.OrdinalIgnoreCase)) return value;
        }

        return "off";
    }

    private void Compose()
    {
        int selectedIndex = Array.IndexOf(LanguageValues, selectedLanguage);
        ElementBounds backgroundBounds = ElementStdBounds.DialogBackground()
            .WithFixedPadding(GuiStyle.ElementToDialogPadding);

        SingleComposer = capi.Gui
            .CreateCompo("bilingualstory-settings", ElementStdBounds.AutosizedMainDialog)
            .AddShadedDialogBG(backgroundBounds, true)
            .AddDialogTitleBar("BilingualStory", OnTitleBarClose)
            .BeginChildElements(backgroundBounds)
                .AddStaticText(
                    "Secondary language",
                    CairoFont.WhiteSmallText(),
                    ElementBounds.Fixed(0, 42, 300, 30)
                )
                .AddDropDown(
                    LanguageValues,
                    LanguageNames,
                    selectedIndex,
                    OnLanguageChanged,
                    ElementBounds.Fixed(0, 80, 300, 35),
                    "language-dropdown"
                )
                .AddStaticText(
                    "Restart might be required for changes to take full effect.",
                    CairoFont.WhiteSmallText(),
                    ElementBounds.Fixed(0, 125, 430, 30)
                )
                .AddSmallButton(
                    "Save",
                    OnSave,
                    ElementBounds.Fixed(0, 168, 130, 35),
                    EnumButtonStyle.Normal
                )
                .AddSmallButton(
                    "Cancel",
                    OnCancel,
                    ElementBounds.Fixed(145, 168, 130, 35),
                    EnumButtonStyle.Normal
                )
            .EndChildElements()
            .Compose();
    }

    public override void OnGuiOpened()
    {
        selectedLanguage = NormalizeLanguage(BilingualStoryModSystem.Config.SecondaryLanguage);
        Compose();
        base.OnGuiOpened();
    }

    private void OnLanguageChanged(string value, bool selected)
    {
        if (selected) selectedLanguage = NormalizeLanguage(value);
    }

    private bool OnSave()
    {
        saveSettings(selectedLanguage);
        TryClose();
        return true;
    }

    private bool OnCancel()
    {
        TryClose();
        return true;
    }

    private void OnTitleBarClose()
    {
        TryClose();
    }
}
