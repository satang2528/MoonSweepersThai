// Moon Sweepers - Thai translation mod (BepInEx 6 IL2CPP plugin).
//
// What it does:
//  1. Adds "ไทย" (code "thai") to the game's own language list (MoonLoc.Languages).
//  2. Serves the Thai tables to the game's own loader: Resources.Load("Localization/thai")
//     and the intro slides / contract documents ("Moon/NewHire/<Name>.thai").
//  3. Adds a Thai font (Windows' Leelawadee UI, Tahoma as backup) as a TextMeshPro fallback.
//  4. Keeps Thai text inside the original UI: shrinks text that overflows its box
//     (TMP auto-size, never above the original size) and adds a little line spacing so
//     Thai vowels and tone marks of neighbouring lines don't overlap.
// Translations are word-segmented with zero-width spaces so TMP can wrap Thai lines.
//
// By: ST01 - Thai translation made by ST01 (แปลไทย สร้างโดย ST01).

using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MoonCleaners;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace MoonSweepersThai
{
    [BepInPlugin(Guid, "Moon Sweepers Thai", Version)]
    public class ThaiPlugin : BasePlugin
    {
        public const string Guid = "th.moonsweepers.thai";
        public const string Version = "1.0.0";
        public const string Code = "thai";

        internal static ManualLogSource Logger;
        internal static string Dir;
        internal static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase);

        internal static ConfigEntry<bool> SelectThaiOnFirstRun;
        internal static ConfigEntry<string> FontFile;
        internal static ConfigEntry<bool> FitText;
        internal static ConfigEntry<float> MinTextScale;
        internal static ConfigEntry<float> ExtraLineSpacing;

        public override void Load()
        {
            Logger = Log;
            Dir = Path.GetDirectoryName(typeof(ThaiPlugin).Assembly.Location);

            SelectThaiOnFirstRun = Config.Bind("General", "SelectThaiAutomatically", true,
                "When the game's language is left on Automatic, use Thai. Picking another language in Settings still works.");
            FontFile = Config.Bind("Font", "FontFile", "LeelawUI.ttf",
                "Thai font file in C:\\Windows\\Fonts (or a full path). Falls back to Leelawadee / Tahoma if missing.");
            FitText = Config.Bind("Layout", "FitTextToBox", true,
                "Shrink Thai text that would overflow its box (never larger than the game's size).");
            MinTextScale = Config.Bind("Layout", "MinTextScale", 0.6f,
                "Smallest size text may shrink to, as a fraction of the game's size (0.3 - 1.0).");
            ExtraLineSpacing = Config.Bind("Layout", "ExtraLineSpacing", 14f,
                "Extra line spacing (TMP em/100 units) for Thai text, so tone marks of stacked lines don't overlap.");

            if (!LoadFile("Localization/thai", "thai.po")) { Log.LogError("thai.po missing: the mod is not active."); return; }
            LoadFile("Moon/NewHire/IntroSlides.thai", "IntroSlides.thai.md");
            LoadFile("Moon/NewHire/PlayerContract.thai", "PlayerContract.thai.md");

            AddLanguage();
            new Harmony(Guid).PatchAll(typeof(ThaiPlugin).Assembly);
            AddComponent<ThaiKeeper>();
            Log.LogInfo("Thai translation loaded. By: ST01");
        }

        static bool LoadFile(string resourcePath, string fileName)
        {
            var p = Path.Combine(Dir, fileName);
            if (!File.Exists(p)) { Logger.LogWarning("Missing " + p); return false; }
            Files[resourcePath] = File.ReadAllText(p);
            return true;
        }

        internal static void AddLanguage()
        {
            var langs = MoonLoc.Languages;
            if (langs == null) { Logger.LogError("MoonLoc.Languages is null"); return; }
            MoonLoc.Language english = null;
            foreach (var l in langs)
            {
                if (l == null) continue;
                if (l.code == Code) return;
                if (l.code == MoonLoc.English) english = l;
            }
            // Copy english's culture (keeps Gregorian dates / '.' decimals) and font setting.
            var thai = new MoonLoc.Language(Code, "ไทย", english?.culture ?? "en-US", english?.cjk);
            var arr = new Il2CppReferenceArray<MoonLoc.Language>(langs.Length + 1);
            for (int i = 0; i < langs.Length; i++) arr[i] = langs[i];
            arr[langs.Length] = thai;
            MoonLoc.Languages = arr;
            Logger.LogInfo($"Added language 'thai' ({arr.Length} languages).");
        }

        internal static bool IsThai(string s)
        {
            if (s == null) return false;
            foreach (var c in s) if (c >= '\u0E00' && c <= '\u0E7F') return true;
            return false;
        }

        internal static bool ThaiActive
        {
            get { try { return MoonLoc.Code == Code; } catch { return false; } }
        }
    }

    // ---------------------------------------------------------------- resources

    // The game has no Thai TextAssets, so when it falls back to the English document
    // (asset "IntroSlides" / "PlayerContract") hand it the Thai text instead.
    [HarmonyPatch(typeof(TextAsset), nameof(TextAsset.text), MethodType.Getter)]
    static class TextAssetTextPatch
    {
        static void Postfix(TextAsset __instance, ref string __result)
        {
            if (!ThaiPlugin.ThaiActive || __instance == null) return;
            string name;
            try { name = __instance.name; } catch { return; }
            if (ThaiPlugin.Files.TryGetValue("Moon/NewHire/" + name + ".thai", out var thai)) __result = thai;
        }
    }

    // The game's loader finds no "Localization/thai" asset: give it the Thai table here.
    [HarmonyPatch(typeof(MoonLoc), nameof(MoonLoc.Load))]
    static class MoonLocLoadPatch
    {
        static void Postfix(string code)
        {
            if (code != ThaiPlugin.Code) return;
            try
            {
                var thai = MoonLoc.Find(ThaiPlugin.Code);
                if (thai != null && MoonLoc.current?.code != ThaiPlugin.Code) MoonLoc.current = thai;
                var table = MoonLoc.table;
                if (table == null || table.Count < 100)
                    MoonLoc.table = MoonLoc.Parse(ThaiPlugin.Files["Localization/thai"]);
                ThaiPlugin.Logger.LogInfo($"Thai active ({MoonLoc.table.Count} entries, code={MoonLoc.Code}).");
                MoonLoc.Changed?.Invoke();
            }
            catch (Exception e) { ThaiPlugin.Logger.LogError(e); }
            ThaiFonts.Apply(true);
        }
    }

    [HarmonyPatch(typeof(MoonLoc), nameof(MoonLoc.Resolve))]
    static class MoonLocResolvePatch
    {
        static void Postfix(ref string __result)
        {
            if (!ThaiPlugin.SelectThaiOnFirstRun.Value || __result == ThaiPlugin.Code) return;
            string choice;
            try { choice = MoonLoc.Choice; } catch { return; }
            string auto;
            try { auto = MoonLoc.Automatic; } catch { auto = null; }
            if (string.IsNullOrEmpty(choice) || choice == auto) __result = ThaiPlugin.Code;
        }
    }

    // ---------------------------------------------------------------- flag + credit

    // Language buttons load "Moon/UI/Flags/<code>". There is no "thai" flag asset,
    // so draw the Thai flag (red-white-blue-white-red, 1:1:2:1:1) and hand it over.
    [HarmonyPatch(typeof(Resources), nameof(Resources.Load), typeof(string), typeof(Il2CppSystem.Type))]
    static class FlagLoadPatch
    {
        static Texture2D tex;
        static Sprite sprite;
        static bool logged;

        static void Postfix(string path, Il2CppSystem.Type systemTypeInstance, ref Object __result)
        {
            if (__result != null || path == null || !path.EndsWith("/Flags/" + ThaiPlugin.Code, StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                var typeName = systemTypeInstance?.Name ?? "";
                if (!logged) { logged = true; ThaiPlugin.Logger.LogInfo($"Thai flag requested as {typeName}."); }
                var t = Flag();
                if (typeName == "Sprite")
                    __result = sprite ??= Keep(Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f));
                else
                    __result = t;
            }
            catch (Exception e) { ThaiPlugin.Logger.LogError(e); }
        }

        static T Keep<T>(T o) where T : Object { o.hideFlags = HideFlags.HideAndDontSave; Object.DontDestroyOnLoad(o); return o; }

        static Texture2D Flag()
        {
            if (tex != null) return tex;
            const int w = 90, h = 60;
            var red = new Color32(0xA5, 0x19, 0x31, 0xFF);
            var white = new Color32(0xF4, 0xF5, 0xF8, 0xFF);
            var blue = new Color32(0x2D, 0x2A, 0x4A, 0xFF);
            tex = Keep(new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "thai", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear });
            var px = new Il2CppStructArray<Color32>(w * h);
            for (int y = 0; y < h; y++)
            {
                int band = y * 6 / h; // 0..5 from the bottom
                var c = band == 0 || band == 5 ? red : band == 1 || band == 4 ? white : blue;
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }
    }

    // Credit line under the language list.
    [HarmonyPatch(typeof(MoonSettingsScreen), nameof(MoonSettingsScreen.BuildLanguage))]
    static class CreditPatch
    {
        public const string Text = "แปลไทยโดย ST01";

        static void Postfix(MoonSettingsScreen __instance)
        {
            try
            {
                var pages = __instance.pages;
                if (pages == null || !pages.TryGetValue(MoonSettingsScreen.Tab.Language, out var page) || page == null) return;
                var root = page.rect;
                int before = root != null ? root.childCount : 0;
                __instance.Caption(page, Text);
                if (root == null || root.childCount <= before) return;

                // Caption is placed above the last row of language buttons: move it below them.
                var corners = new Il2CppStructArray<Vector3>(4);
                float lowest = float.MaxValue, captionTop = float.MinValue, captionBottom = float.MaxValue;
                for (int i = 0; i < root.childCount; i++)
                {
                    var rt = root.GetChild(i).TryCast<RectTransform>();
                    if (rt == null || !rt.gameObject.activeSelf) continue;
                    rt.GetWorldCorners(corners);
                    if (i < before) lowest = Math.Min(lowest, corners[0].y);
                    else { captionTop = Math.Max(captionTop, corners[1].y); captionBottom = Math.Min(captionBottom, corners[0].y); }
                }
                if (lowest == float.MaxValue || captionTop == float.MinValue) return;
                float gap = (captionTop - captionBottom) * 0.6f;
                float shift = captionTop - (lowest - gap);
                if (shift <= 0) return;
                for (int i = before; i < root.childCount; i++)
                {
                    var t = root.GetChild(i);
                    t.position -= new Vector3(0, shift, 0);
                }
            }
            catch (Exception e) { ThaiPlugin.Logger.LogError(e); }
        }
    }

    // ---------------------------------------------------------------- fonts

    static class ThaiFonts
    {
        static TMP_FontAsset font;
        static bool failed;
        static int lastFontCount = -1;

        static TMP_FontAsset Font
        {
            get
            {
                if (font != null || failed) return font;
                var fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                var tries = new List<string>();
                var cfg = ThaiPlugin.FontFile.Value;
                if (!string.IsNullOrWhiteSpace(cfg)) tries.Add(Path.IsPathRooted(cfg) ? cfg : Path.Combine(fontsDir, cfg));
                tries.Add(Path.Combine(ThaiPlugin.Dir, "ThaiFont.ttf"));
                foreach (var f in new[] { "LeelawUI.ttf", "leelawad.ttf", "tahoma.ttf" }) tries.Add(Path.Combine(fontsDir, f));
                foreach (var p in tries)
                {
                    if (!File.Exists(p)) continue;
                    try
                    {
                        font = TMP_FontAsset.CreateFontAsset(p, 0, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                            AtlasPopulationMode.Dynamic, true);
                        if (font == null) continue;
                        font.name = "Thai Fallback (" + Path.GetFileNameWithoutExtension(p) + ")";
                        font.hideFlags = HideFlags.DontUnloadUnusedAsset;
                        ThaiPlugin.Logger.LogInfo("Thai font: " + p);
                        return font;
                    }
                    catch (Exception e) { ThaiPlugin.Logger.LogWarning($"Font {p}: {e.Message}"); }
                }
                failed = true;
                ThaiPlugin.Logger.LogError("No Thai font found: Thai text will show as boxes.");
                return null;
            }
        }

        // Adds the Thai font as the first fallback of every TMP font asset that doesn't have it.
        internal static void Apply(bool force)
        {
            try
            {
                var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>());
                if (!force && all.Length == lastFontCount) return;
                var thai = Font;
                if (thai == null) return;
                lastFontCount = all.Length;
                bool changed = false;
                foreach (var o in all)
                {
                    var fa = o.TryCast<TMP_FontAsset>();
                    if (fa == null || fa.Pointer == thai.Pointer) continue;
                    var list = fa.fallbackFontAssetTable;
                    if (list == null) { list = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>(); fa.fallbackFontAssetTable = list; }
                    if (Contains(list, thai)) continue;
                    list.Add(thai);
                    changed = true;
                }
                var global = TMP_Settings.fallbackFontAssets;
                if (global != null && !Contains(global, thai)) { global.Add(thai); changed = true; }
                if (changed) RefreshTexts();
            }
            catch (Exception e) { ThaiPlugin.Logger.LogWarning("Font fallback: " + e.Message); }
        }

        static bool Contains(Il2CppSystem.Collections.Generic.List<TMP_FontAsset> list, TMP_FontAsset f)
        {
            foreach (var x in list) if (x != null && x.Pointer == f.Pointer) return true;
            return false;
        }

        static void RefreshTexts()
        {
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_Text>()))
            {
                var t = o.TryCast<TMP_Text>();
                if (t == null || !ThaiPlugin.IsThai(t.text)) continue;
                ThaiFit.Fit(t, t.text);
                t.SetAllDirty();
            }
        }
    }

    [HarmonyPatch(typeof(MoonFonts), nameof(MoonFonts.UseLanguage))]
    static class UseLanguagePatch { static void Postfix() => ThaiFonts.Apply(true); }

    [HarmonyPatch(typeof(MoonFonts), nameof(MoonFonts.Restore))]
    static class RestorePatch { static void Postfix() => ThaiFonts.Apply(true); }

    public class ThaiKeeper : MonoBehaviour
    {
        public ThaiKeeper(IntPtr ptr) : base(ptr) { }
        float next;
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1.5f;
            ThaiFonts.Apply(false);
        }
    }

    // ---------------------------------------------------------------- layout

    static class ThaiFit
    {
        // One entry per TMP component already adjusted (keyed by native pointer).
        static readonly Dictionary<IntPtr, float> done = new();

        static readonly System.Text.RegularExpressions.Regex Cspace =
            new(@"</?cspace(=[^>]*)?>", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        // Letter tracking spreads Thai words apart and pulls vowels/tone marks off their letters.
        internal static string NoTracking(TMP_Text t, string s)
        {
            if (s == null || !ThaiPlugin.IsThai(s)) return s;
            try { if (t != null && t.characterSpacing > 0f) t.characterSpacing = 0f; } catch { }
            return s.IndexOf("cspace", StringComparison.OrdinalIgnoreCase) >= 0 ? Cspace.Replace(s, "") : s;
        }

        internal static void Fit(TMP_Text t, string s)
        {
            if (t == null || !ThaiPlugin.IsThai(s)) return;
            var ptr = t.Pointer;
            if (done.ContainsKey(ptr)) return;
            try
            {
                var size = t.fontSize;
                done[ptr] = size;
                t.lineSpacing += ThaiPlugin.ExtraLineSpacing.Value;
                // Wide letter tracking (used on English caps headings) pulls Thai marks off their letters.
                if (t.characterSpacing > 0f) t.characterSpacing = 0f;
                if (!ThaiPlugin.FitText.Value || t.enableAutoSizing) return;
                var r = t.rectTransform.rect;
                if (r.width < 24f || r.height < 8f) return; // box sized by content: nothing to overflow
                var min = Mathf.Clamp(ThaiPlugin.MinTextScale.Value, 0.3f, 1f);
                t.fontSizeMax = size;
                t.fontSizeMin = Mathf.Max(6f, size * min);
                t.enableAutoSizing = true;
            }
            catch { }
            if (done.Count > 20000) done.Clear();
        }
    }

    [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
    static class TextSetterPatch
    {
        static void Prefix(TMP_Text __instance, ref string value) => value = ThaiFit.NoTracking(__instance, value);
        static void Postfix(TMP_Text __instance, string value) => ThaiFit.Fit(__instance, value);
    }

    [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.SetText), typeof(string), typeof(bool))]
    static class SetTextPatch
    {
        static void Prefix(TMP_Text __instance, ref string sourceText) => sourceText = ThaiFit.NoTracking(__instance, sourceText);
        static void Postfix(TMP_Text __instance, string sourceText) => ThaiFit.Fit(__instance, sourceText);
    }

    // Headings get letter tracking after their text is set: keep it off for Thai text.
    [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.characterSpacing), MethodType.Setter)]
    static class CharacterSpacingPatch
    {
        static void Prefix(TMP_Text __instance, ref float value)
        {
            if (value <= 0f) return;
            try { if (ThaiPlugin.IsThai(__instance.text)) value = 0f; } catch { }
        }
    }

    // ---------------------------------------------------------------- key names

    // Key labels come from the Windows keyboard layout: with the Thai layout active,
    // F shows as "ด", Q as "ๆ" and so on. Always show the English key cap instead.
    static class KeyLabels
    {
        internal static bool NonAscii(string s)
        {
            if (s == null) return false;
            foreach (var c in s) if (c > '\u007F') return true;
            return false;
        }

        internal static string English(Key key)
        {
            var n = key.ToString();
            if (n.Length == 1) return n;                                   // A - Z
            if (n.StartsWith("Digit") && n.Length == 6) return n.Substring(5); // Digit0 - Digit9
            return key switch
            {
                Key.Backquote => "`", Key.Minus => "-", Key.Equals => "=",
                Key.LeftBracket => "[", Key.RightBracket => "]", Key.Backslash => "\\",
                Key.Semicolon => ";", Key.Quote => "'", Key.Comma => ",",
                Key.Period => ".", Key.Slash => "/", Key.OEM1 => "OEM1", Key.OEM2 => "OEM2",
                _ => n.ToUpperInvariant(),
            };
        }
    }

    [HarmonyPatch(typeof(MoonInput), nameof(MoonInput.KeyName))]
    static class KeyNamePatch
    {
        static void Postfix(Key key, ref string __result)
        {
            if (KeyLabels.NonAscii(__result)) __result = KeyLabels.English(key);
        }
    }

    [HarmonyPatch]
    static class DisplayNamePatch
    {
        static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(InputControl), nameof(InputControl.displayName));
            yield return AccessTools.PropertyGetter(typeof(InputControl), nameof(InputControl.shortDisplayName));
        }

        static void Postfix(InputControl __instance, ref string __result)
        {
            if (!KeyLabels.NonAscii(__result)) return;
            try
            {
                var k = __instance.TryCast<KeyControl>();
                if (k != null) __result = KeyLabels.English(k.keyCode);
            }
            catch { }
        }
    }
}
