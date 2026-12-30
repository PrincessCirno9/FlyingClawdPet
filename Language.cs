using System;
using System.Globalization;

internal static class Ui
{
    // Windows display language, independent of regional number/date formatting.
    public static readonly bool Chinese = SelectLanguage();

    static bool SelectLanguage()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 1; i + 1 < args.Length; i++)
        {
            if (args[i] != "--lang") continue;
            if (args[i + 1] == "zh") return true;
            if (args[i + 1] == "en") return false;
        }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
    }

    public static string T(string zh, string en) { return Chinese ? zh : en; }
}
