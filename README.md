# Moon Sweepers - Thai Translation (source)

Thai translation mod for [Moon Sweepers](https://store.steampowered.com/app/5335510/) (Steam, Unity 6 IL2CPP).
Thai translation by ST01. Made with the help of AI (Claude by Anthropic) and tested in game.

Nexus Mods page: https://www.nexusmods.com/moonsweepers/mods/209

This repository holds everything the released archive is built from:

| Path | What it is |
|---|---|
| `source/Plugin.cs` | The BepInEx 6 IL2CPP plugin (`MoonSweepersThai.dll`): adds the "ไทย" language, serves the Thai tables, adds a Thai font fallback, fits text to boxes, keeps key labels in English, draws the Thai flag. |
| `source/MoonSweepersThai.csproj` | Build project for the plugin. |
| `source/translation/th_*.tsv` | The Thai translations (`index<TAB>text`), 2,380 strings. |
| `source/translation/template.json` | The game's English source strings the indexes refer to. |
| `source/translation/*.thai.md` | Thai intro slides and employment contract. |
| `source/translation/build_po.py` | Builds `thai.po` (checks placeholders/tags, inserts Thai word breaks, lifts tone marks). |
| `ติดตั้งอัตโนมัติ.bat` / `ถอนการติดตั้ง.bat` | Install / uninstall launchers. They only run the PowerShell scripts below. |
| `MoonSweepersThai/tools/*.ps1` | Installer and uninstaller scripts (plain text, readable). |

## What the installer does

`MoonSweepersThai/tools/install.ps1`:

1. Finds the game folder from the Steam libraries (registry + `libraryfolders.vdf`), or uses the folder given.
2. If `BepInEx\core\BepInEx.Unity.IL2CPP.dll` is missing, downloads the official
   BepInEx 6.0.0-be.791 "Unity IL2CPP win x64" zip from
   `https://builds.bepinex.dev/projects/bepinex_be/791/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.791%2Bb782da4.zip`,
   checks its SHA256 (`BB1C510909B69522733791F3A0817A487379A52DA6468A492F1C9C19B3EC6F9A`),
   and extracts it into the game folder.
3. Copies `BepInEx\plugins\MoonSweepersThai` into the game folder.
4. Starts the game with `steam://rungameid/5335510`.

It downloads nothing else, and it writes only inside the game folder and a temporary folder that it deletes.
`uninstall.ps1` moves the mod files, and BepInEx if the user agrees, to the Recycle Bin.

## Build

Requirements:

- .NET SDK 6 or newer
- Moon Sweepers with BepInEx 6 IL2CPP (be.791) installed and started once, so that `BepInEx\interop` exists
- For the translation table only: Python 3 with `pythainlp` (`pip install pythainlp`)

Plugin:

```
cd source
dotnet build -c Release -p:GameDir="C:\path\to\Moon Sweepers"
```

The output is `source\bin\Release\MoonSweepersThai.dll`.
Copy it to `MoonSweepersThai\BepInEx\plugins\MoonSweepersThai\`.

Translation files:

```
cd source\translation
python build_po.py
```

This writes `thai.po`, `IntroSlides.thai.md` and `PlayerContract.thai.md` to
`MoonSweepersThai\BepInEx\plugins\MoonSweepersThai\`.

## Release archive layout

```
MoonSweepersThai-1.0.0/
  ติดตั้งอัตโนมัติ.bat, ถอนการติดตั้ง.bat, วิธีติดตั้ง.txt, README.txt
  MoonSweepersThai/BepInEx/plugins/MoonSweepersThai/
    MoonSweepersThai.dll, thai.po, IntroSlides.thai.md, PlayerContract.thai.md
  MoonSweepersThai/tools/
    common.ps1, install.ps1, uninstall.ps1
```

Moon Sweepers and its original text belong to the game's developers. BepInEx belongs to the BepInEx team.
