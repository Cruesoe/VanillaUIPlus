using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace VanillaUIPlus;

/// <summary>Cleared on UI scale or language change and capped in size.</summary>
public static class TextCache
{
    private const int MaxEntries = 512;

    private static readonly Dictionary<(int Width, GameFont Font, string Text), string> Truncated =
        new Dictionary<(int, GameFont, string), string>();

    private static readonly Dictionary<(int Width, string Text), float> WrappedHeights =
        new Dictionary<(int, string), float>();

    private static readonly Dictionary<string, float> Widths = new Dictionary<string, float>();
    private static readonly Dictionary<string, string> Translations = new Dictionary<string, string>();
    private static readonly Dictionary<(string Key, string Argument), string> Formatted = new Dictionary<(string, string), string>();
    private static readonly Dictionary<(string Key, string First, string Second), string> Formatted2 = new Dictionary<(string, string, string), string>();
    private static readonly Dictionary<string, string> Tips = new Dictionary<string, string>();
    private static readonly Dictionary<(string First, string Second), string> JoinedTexts = new Dictionary<(string, string), string>();

    private static float cachedScale = -1f;
    private static LoadedLanguage? cachedLanguage;
    private static int generation;

    /// <summary>Changes whenever the UI scale or language does, so callers can drop their own cached text.</summary>
    public static int Generation
    {
        get
        {
            EnsureFresh();
            return generation;
        }
    }

    public static float Width(string text)
    {
        EnsureFresh();
        if (Widths.TryGetValue(text, out float cached))
        {
            return cached;
        }

        GameFont font = Text.Font;
        Text.Font = GameFont.Small;
        float result = Text.CalcSize(text).x;
        Text.Font = font;
        if (Widths.Count >= MaxEntries)
        {
            Widths.Clear();
        }

        Widths[text] = result;
        return result;
    }

    // A keyed string with no arguments, translated once per language.
    public static string Key(string key)
    {
        EnsureFresh();
        if (!Translations.TryGetValue(key, out string? cached))
        {
            cached = key.Translate();
            Translations[key] = cached;
        }

        return cached;
    }

    // A keyed string with one argument, translated once per language and argument.
    public static string Key(string key, string argument)
    {
        EnsureFresh();
        (string, string) entry = (key, argument);
        if (!Formatted.TryGetValue(entry, out string? cached))
        {
            cached = key.Translate(argument).Resolve();
            if (Formatted.Count >= MaxEntries)
            {
                Formatted.Clear();
            }

            Formatted[entry] = cached;
        }

        return cached;
    }

    // A keyed string with two arguments, translated once per language and arguments.
    public static string Key(string key, string first, string second)
    {
        EnsureFresh();
        (string, string, string) entry = (key, first, second);
        if (!Formatted2.TryGetValue(entry, out string? cached))
        {
            cached = key.Translate(first, second).Resolve();
            if (Formatted2.Count >= MaxEntries)
            {
                Formatted2.Clear();
            }

            Formatted2[entry] = cached;
        }

        return cached;
    }

    // The tooltip keyed as the label key plus "Tip".
    public static string Tip(string labelKey)
    {
        EnsureFresh();
        if (!Tips.TryGetValue(labelKey, out string? cached))
        {
            cached = (labelKey + "Tip").Translate();
            Tips[labelKey] = cached;
        }

        return cached;
    }

    // Two texts joined by a blank line, built once per pair.
    public static string Joined(string first, string second)
    {
        EnsureFresh();
        (string, string) entry = (first, second);
        if (!JoinedTexts.TryGetValue(entry, out string? cached))
        {
            cached = first + "\n\n" + second;
            if (JoinedTexts.Count >= MaxEntries)
            {
                JoinedTexts.Clear();
            }

            JoinedTexts[entry] = cached;
        }

        return cached;
    }

    // GenText.Truncate in the current font, cached per width and font; the game's own cache is keyed by text alone.
    public static string Truncate(string? text, float width)
    {
        if (text.NullOrEmpty())
        {
            return string.Empty;
        }

        EnsureFresh();
        (int, GameFont, string) key = (Mathf.RoundToInt(width), Text.Font, text!);
        if (Truncated.TryGetValue(key, out string? cached))
        {
            return cached;
        }

        // No cache passed to the game's own call: this dictionary is the cache.
        string result = GenText.Truncate(text!, width, null);
        if (Truncated.Count >= MaxEntries)
        {
            Truncated.Clear();
        }

        Truncated[key] = result;
        return result;
    }

    public static float WrappedHeight(string? text, float width)
    {
        if (text.NullOrEmpty())
        {
            return Text.LineHeight;
        }

        EnsureFresh();
        (int, string) key = (Mathf.RoundToInt(width), text!);
        if (WrappedHeights.TryGetValue(key, out float cached))
        {
            return cached;
        }

        float result = Text.CalcHeight(text!, width);
        Store(WrappedHeights, key, result);
        return result;
    }

    private static void Store<T>(Dictionary<(int, string), T> cache, (int, string) key, T value)
    {
        if (cache.Count >= MaxEntries)
        {
            cache.Clear();
        }

        cache[key] = value;
    }

    private static void EnsureFresh()
    {
        float scale = Prefs.UIScale;
        LoadedLanguage language = LanguageDatabase.activeLanguage;
        if (scale == cachedScale && language == cachedLanguage)
        {
            return;
        }

        cachedScale = scale;
        cachedLanguage = language;
        generation++;
        Truncated.Clear();
        WrappedHeights.Clear();
        Widths.Clear();
        Translations.Clear();
        Formatted.Clear();
        Formatted2.Clear();
        Tips.Clear();
        JoinedTexts.Clear();
    }
}
