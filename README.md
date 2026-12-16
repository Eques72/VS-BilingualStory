# BilingualStory

A client-side [Vintage Story](https://www.vintagestory.at/) mod that displays a second language translation beside item, block, and creature names. 
For example, an English name can appear as `Parsnip [Panais]` when French is selected as the secondary language.

## Features

- Adds available translations to held item, block names, and creature names, in Inventory and in some tooltips.
- Lets you select a secondary language in the in-game settings dialog.
- Optionally shortens long translations with an ellipsis using a configurable character limit.

## Requirements

- Vintage Story **1.22.0** or (?)greater. See [`modinfo.json`](BilingualStory/modinfo.json) for the declared dependency.

## Installation

### ModDB
1. Visit [Mod Page](https://mods.vintagestory.at/bilingualstory) and press install/download button.

### Manual
1. Download the latest `bilingualstory_<version>.zip` from the project's [GitHub Releases](../../releases) page.
2. Place the zip in designated `VintagestoryData/Mods/` folder.
3. Run any world with this mod enabled, then find config file in `VintagestoryData/ModConfig/` and edit it to match your prefs. See [Configuration](##Configuration).

## Usage

- Run `.bilingual` in chat to open the language settings.
- Run `.bilingualtoggle` to switch the secondary language between its current/recent selection and Off.
- Restart the game after changing the language in the dialog for all changes to take effect.

The main language is the language selected by Vintage Story. The secondary language is selected independently. If it matches the main language, the mod treats it as Off.

## Configuration

The mod creates `ModConfig/bilingualstory.json` in the `VintagestoryData/ModConfig/` directory. Settings can be adjusted in the in-game dialog or by editing this file while the game is closed.

| Setting | Default | Description |
| --- | --- | --- |
| `SecondaryLanguage` | `"en"` | Secondary language code, or `"off"` to disable translations. |
| `Separator` | `" ["` | Text inserted between the main name and the translation. |
| `ClosingSeparator` | `"]"` | Text appended after the translation. |
| `ShowMissingTranslationMarker` | `true` | Whether to show a marker when a translation is unavailable. |
| `MissingTranslationMarker` | `"_"` | Marker shown when a translation is unavailable. Leave empty if such indicator is not needed. |
| `CharacterLimit` | `null` | Optional soft limit for the combined name. When exceeded, the translation is shortened and suffixed with `...`; the minimum retained text and ellipsis can make the final name exceed the limit. Values below 45 are ignored. |

### Default:

```json
{
  "SecondaryLanguage": "en",
  "Separator": " [",
  "ClosingSeparator": "]",
  "ShowMissingTranslationMarker": true,
  "MissingTranslationMarker": "_",
  "CharacterLimit": null
}
```

### Example:

```json
{
  "SecondaryLanguage": "fr",
  "Separator": " {",
  "ClosingSeparator": "}",
  "ShowMissingTranslationMarker": true,
  "MissingTranslationMarker": "x",
  "CharacterLimit": 70
}
```

## Links

- [Vintage Story](https://www.vintagestory.at/)
- [Report a bug or request a feature](../../issues)
- [Releases](../../releases)
- [MIT License](LICENSE)
