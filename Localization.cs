using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;

partial class Bar
{
    static readonly CultureInfo windowsUI = CultureInfo.CurrentUICulture;
    static readonly string[] languageCodes = { "auto", "nb", "en" };
    static readonly Dictionary<string, string> english = ReadStrings("en");
    static Dictionary<string, string> strings = english;
    static CultureInfo displayCulture;

    static string ResolveLanguage(string preference, CultureInfo windows)
    {
        if (preference == "nb" || preference == "en")
            return preference;
        switch (windows.TwoLetterISOLanguageName)
        {
        case "nb":
        case "nn":
        case "no":
            return "nb";
        default:
            return "en";
        }
    }
    static Dictionary<string, string> ReadStrings(string code)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var reader = new StreamReader(
                   Assembly.GetExecutingAssembly().GetManifestResourceStream("Languages." + code)))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int split = line.IndexOf('=');
                if (split > 0)
                    result.Add(line.Substring(0, split), line.Substring(split + 1).Replace("\\n", "\n"));
            }
        }
        return result;
    }
    static void ApplyLanguage()
    {
        string code = ResolveLanguage(c.Language, windowsUI);
        strings = code == "en" ? english : ReadStrings(code);
        displayCulture = CultureInfo.GetCultureInfo(code == "nb" ? "nb-NO" : "en-US");
        Thread.CurrentThread.CurrentUICulture = displayCulture;
    }
    static string T(string key)
    {
        string value;
        return strings.TryGetValue(key, out value) ? value : english[key];
    }
    // Only application-defined exceptions contain messages in the selected language.
    sealed class UserError : IOException
    {
        public UserError(string message, Exception inner = null) : base(message, inner) {}
    }
    static string Explain(Exception e)
    {
        if (e is UserError)
            return e.Message;
        string key = e is UnauthorizedAccessException                                ? "AccessDenied"
                     : e is FileNotFoundException || e is DirectoryNotFoundException ? "MissingFile"
                     : e is IOException                                              ? "FileError"
                                                                                     : "Failed";
        return T(key) + " (" + T("ErrorCode") + " 0x" + e.HResult.ToString("X8") + ")";
    }
    static void Error(Exception e, string context = null)
    {
        MessageBox.Show((context == null ? "" : context + "\n") + Explain(e), "QuickBar 11",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
