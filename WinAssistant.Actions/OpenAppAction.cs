using System.Diagnostics;

namespace WinAssistant.Actions;

public class OpenAppAction : IAction
{
    public string Name => "open_app";

    private static readonly Dictionary<string, string> KnownApps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "chrome",
        ["کروم"] = "chrome",
        ["notepad"] = "notepad",
        ["نوت پد"] = "notepad",
        ["calculator"] = "calc",
        ["ماشین حساب"] = "calc",
        ["explorer"] = "explorer",
        ["فایل منیجر"] = "explorer",
        ["word"] = "winword",
        ["وورد"] = "winword",
        ["excel"] = "excel",
        ["اکسل"] = "excel",
        ["firefox"] = "firefox",
        ["فایرفاکس"] = "firefox",
        ["telegram"] = "Telegram.exe",
        ["تلگرام"] = "Telegram.exe",
        ["vscode"] = "Code.exe",
        ["vs code"] = "Code.exe",
        ["وی اس کد"] = "Code.exe",
    };

    private static readonly string[] SearchRoots =
    {
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
    };

    public Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("name", out var appName) || string.IsNullOrWhiteSpace(appName))
            return Task.FromResult(new ActionResult { Message = "❌ اسم برنامه مشخص نشده." });

        var trimmedName = appName.Trim();
        var exeName = KnownApps.TryGetValue(trimmedName, out var mapped) ? mapped : trimmedName;

        if (TryStart(exeName))
            return Task.FromResult(new ActionResult { Message = $"✅ در حال باز کردن {appName}..." });

        var foundPath = SearchForExecutable(exeName);
        if (foundPath is not null && TryStart(foundPath))
            return Task.FromResult(new ActionResult { Message = $"✅ در حال باز کردن {appName}..." });

        return Task.FromResult(new ActionResult { Message = $"❌ نتونستم {appName} رو پیدا کنم. مطمئن شو نصب شده." });
    }

    public Task<ActionResult> ContinueAsync(string userReply) =>
        Task.FromResult(new ActionResult { Message = "این اکشن نیازی به ادامه‌ی مکالمه نداره." });

    private static bool TryStart(string fileName)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = fileName, UseShellExecute = true });
            return true;
        }
        catch { return false; }
    }

    private static string? SearchForExecutable(string exeName)
    {
        var searchName = exeName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exeName : exeName + ".exe";

        foreach (var root in SearchRoots)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
            try
            {
                var found = Directory.EnumerateFiles(root, searchName, new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    MaxRecursionDepth = 4,
                    IgnoreInaccessible = true
                }).FirstOrDefault();
                if (found is not null) return found;
            }
            catch { }
        }
        return null;
    }
}