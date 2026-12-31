using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

internal static class Ui
{
    public const string Auto = "auto", Zh = "zh", En = "en";
    public static readonly string[] Languages = { Auto, Zh, En };
    // --lang is a one-run preview. Only an explicit selection replaces the saved preference.
    public static string Preference { get; private set; }
    public static string Mode { get; private set; }
    public static bool Chinese { get; private set; }

    static Ui() { Load(new string[0]); }

    public static string Label(string mode)
    {
        if (mode == Zh) return "简体中文";
        if (mode == En) return "English";
        return T("跟随系统", "System default");
    }

    static string Normalize(string value)
    {
        return value == Zh || value == En ? value : Auto;
    }

    static void Apply(string mode)
    {
        Mode = Normalize(mode);
        Chinese = Mode == Zh || (Mode == Auto && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh");
    }

    public static void Load(IEnumerable<string> lines)
    {
        Preference = Auto;
        foreach (string line in lines)
            if (line.StartsWith("language=", StringComparison.OrdinalIgnoreCase))
                Preference = Normalize(line.Substring(9).Trim().ToLowerInvariant());
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 1; i + 1 < args.Length; i++)
        {
            if (args[i] != "--lang") continue;
            if (Array.IndexOf(Languages, args[i + 1]) >= 0) { Apply(args[i + 1]); return; }
        }
        Apply(Preference);
    }

    public static void Select(string mode)
    {
        Apply(mode);
        Preference = Mode;
    }

    // Setup and the pet share only this one key. Preserve hats, timers, reminders and future fields.
    public static bool SaveLanguage(string path)
    {
        string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            bool exists = File.Exists(path);
            var lines = new List<string>();
            if (exists)
                foreach (string line in File.ReadAllLines(path))
                    if (!line.StartsWith("language=", StringComparison.OrdinalIgnoreCase)) lines.Add(line);
            lines.Add("language=" + Preference);
            File.WriteAllLines(tmp, lines.ToArray(), new UTF8Encoding(false));
            if (exists) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public static string T(string zh, string en) { return Chinese ? zh : en; }

    // Keep application-provided text bilingual for as long as an alert remains active.
    // Verbatim content from a session is never translated.
    public struct Phrase
    {
        readonly string zh, en;
        public Phrase(string chinese, string english) { zh = chinese; en = english; }
        public static implicit operator Phrase(string original) { return new Phrase(original, original); }
        public string Text { get { return T(zh, en) ?? ""; } }
    }
}
