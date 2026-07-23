using System.Data.OleDb;
using System.Diagnostics;
using System.Text;

namespace WinAssistant.Actions;

public class SearchFileAction : IAction
{
    public string Name => "search_file";

    private const string ConnectionString =
        "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';";

    private enum PendingStep { None, AskingType, AskingDrive }

    private PendingStep _step = PendingStep.None;
    private string? _pendingQuery;
    private string _pendingType = "unknown";
    private readonly List<string> _triedDrives = new();

    public async Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("query", out var query) || string.IsNullOrWhiteSpace(query))
            return new ActionResult { Message = "❌ عبارت جستجو مشخص نشده." };

        var trimmedQuery = query.Trim();
        var type = parameters.TryGetValue("type", out var t) ? t.Trim().ToLowerInvariant() : "unknown";

        // اگه نوع (فایل/پوشه) نامشخص بود، اول همین رو بپرس
        if (type != "file" && type != "folder")
        {
            _pendingQuery = trimmedQuery;
            _step = PendingStep.AskingType;

            return new ActionResult
            {
                Message = $"«{query}» دنبال فایل می‌گردی یا پوشه؟",
                NeedsFollowUp = true
            };
        }

        return await SearchWithType(trimmedQuery, type);
    }

    public async Task<ActionResult> ContinueAsync(string userReply)
    {
        if (_step == PendingStep.AskingType)
        {
            var type = ExtractType(userReply);
            if (type is null)
            {
                return new ActionResult
                {
                    Message = "متوجه نشدم. لطفاً بگو «فایل» یا «پوشه».",
                    NeedsFollowUp = true
                };
            }

            _step = PendingStep.None;
            return await SearchWithType(_pendingQuery!, type);
        }

        if (_step == PendingStep.AskingDrive)
        {
            var guessedDrive = ExtractDriveLetter(userReply);
            return await SearchAcrossDrives(guessedDrive);
        }

        return new ActionResult { Message = "چیزی برای ادامه دادن نبود." };
    }

    private async Task<ActionResult> SearchWithType(string query, string type)
    {
        _pendingQuery = query;
        _pendingType = type;

        var indexResults = SearchWindowsIndex(query, type);
        if (indexResults.Count > 0)
        {
            _step = PendingStep.None;
            return OpenAndReport(indexResults);
        }

        // پیدا نشد توی ایندکس -> بپرس کدوم درایو
        _step = PendingStep.AskingDrive;
        _triedDrives.Clear();

        var typeLabel = type == "folder" ? "پوشه" : "فایل";
        return new ActionResult
        {
            Message = $"🔍 {typeLabel} «{query}» توی ایندکس ویندوز پیدا نشد. فکر می‌کنی توی کدوم درایو باشه؟ (مثلاً C یا D)",
            NeedsFollowUp = true
        };
    }

    private async Task<ActionResult> SearchAcrossDrives(string? guessedDrive)
    {
        var allDrives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => d.RootDirectory.FullName)
            .ToList();

        var orderedDrives = allDrives.OrderByDescending(d =>
            guessedDrive is not null && d.StartsWith(guessedDrive, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var drive in orderedDrives)
        {
            if (_triedDrives.Contains(drive)) continue;
            _triedDrives.Add(drive);

            var results = await SearchDriveAsync(drive, _pendingQuery!, _pendingType);
            if (results.Count > 0)
            {
                _step = PendingStep.None;
                return OpenAndReport(results);
            }
        }

        _step = PendingStep.None;
        var finalQuery = _pendingQuery;
        return new ActionResult
        {
            Message = $"🔍 «{finalQuery}» رو توی هیچ‌کدوم از درایوها پیدا نکردم.",
            NeedsFollowUp = false
        };
    }

    private static string? ExtractType(string reply)
    {
        if (reply.Contains("فایل", StringComparison.OrdinalIgnoreCase) ||
            reply.Contains("file", StringComparison.OrdinalIgnoreCase))
            return "file";

        if (reply.Contains("پوشه", StringComparison.OrdinalIgnoreCase) ||
            reply.Contains("فولدر", StringComparison.OrdinalIgnoreCase) ||
            reply.Contains("folder", StringComparison.OrdinalIgnoreCase))
            return "folder";

        return null;
    }

    private static string? ExtractDriveLetter(string reply)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["c"] = "C:\\", ["سی"] = "C:\\",
            ["d"] = "D:\\", ["دی"] = "D:\\",
            ["e"] = "E:\\", ["ای"] = "E:\\",
            ["f"] = "F:\\", ["اف"] = "F:\\",
        };

        foreach (var (key, value) in map)
        {
            if (reply.Contains(key, StringComparison.OrdinalIgnoreCase))
                return value;
        }
        return null;
    }

    private static ActionResult OpenAndReport(List<string> results)
    {
        var topResult = results[0];
        try
        {
            Process.Start(new ProcessStartInfo { FileName = topResult, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            return new ActionResult { Message = $"پیدا شد ولی نتونستم بازش کنم: {topResult}\nخطا: {ex.Message}" };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"✅ در حال باز کردن: {Path.GetFileName(topResult)}");

        if (results.Count > 1)
        {
            sb.AppendLine("\nنتایج دیگه:");
            foreach (var r in results.Skip(1).Take(4))
                sb.AppendLine($"• {Path.GetFileName(r)}");
        }

        return new ActionResult { Message = sb.ToString().Trim() };
    }

    private static List<string> SearchWindowsIndex(string query, string type)
    {
        var results = new List<string>();
        var safeQuery = query.Replace("'", "''");
        var typeFilter = type == "folder" ? "= 'Directory'" : "<> 'Directory'";

        var sql = $"""
            SELECT TOP 10 System.ItemPathDisplay
            FROM SystemIndex
            WHERE CONTAINS(System.FileName, '"{safeQuery}*"')
            AND System.ItemType {typeFilter}
            ORDER BY System.DateModified DESC
            """;

        try
        {
            using var connection = new OleDbConnection(ConnectionString);
            connection.Open();
            using var command = new OleDbCommand(sql, connection);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var path = reader.IsDBNull(0) ? null : reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(path) && path.Length > 3)
                    results.Add(path);
            }
        }
        catch { }

        return results;
    }

    private static Task<List<string>> SearchDriveAsync(string driveRoot, string query, string type)
    {
        return Task.Run(() =>
        {
            var results = new List<string>();

            var priorityFolders = new[]
            {
                Path.Combine(driveRoot, "Videos"),
                Path.Combine(driveRoot, "Movies"),
                Path.Combine(driveRoot, "Downloads"),
                Path.Combine(driveRoot, "Desktop"),
                Path.Combine(driveRoot, "Documents"),
            };

            foreach (var folder in priorityFolders)
            {
                if (!Directory.Exists(folder)) continue;
                results.AddRange(SearchFolder(folder, query, type, maxDepth: 6));
                if (results.Count >= 10) return results.Take(10).ToList();
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            results.AddRange(SearchFolder(driveRoot, query, type, maxDepth: 5, cts.Token));

            return results.Take(10).ToList();
        });
    }

    private static List<string> SearchFolder(string root, string query, string type, int maxDepth, CancellationToken ct = default)
    {
        var results = new List<string>();
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MaxRecursionDepth = maxDepth
        };

        try
        {
            if (type == "folder")
            {
                foreach (var dir in Directory.EnumerateDirectories(root, $"*{query}*", options))
                {
                    if (ct.IsCancellationRequested) break;
                    results.Add(dir);
                    if (results.Count >= 10) break;
                }
            }
            else
            {
                foreach (var file in Directory.EnumerateFiles(root, $"*{query}*", options))
                {
                    if (ct.IsCancellationRequested) break;
                    results.Add(file);
                    if (results.Count >= 10) break;
                }
            }
        }
        catch { }

        return results;
    }
}