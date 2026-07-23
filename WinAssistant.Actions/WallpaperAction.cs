using System.Data.OleDb;
using System.Runtime.InteropServices;

namespace WinAssistant.Actions;

public class WallpaperAction : IAction
{
    public string Name => "set_wallpaper";

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

    private const int SPI_SETDESKWALLPAPER = 20;
    private const int SPIF_UPDATEINIFILE = 0x01;
    private const int SPIF_SENDCHANGE = 0x02;

    public Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("query", out var query) || string.IsNullOrWhiteSpace(query))
            return Task.FromResult(new ActionResult { Message = "❌ اسم عکس مشخص نشده." });

        var results = SearchImageIndex(query.Trim());
        if (results.Count == 0)
            return Task.FromResult(new ActionResult { Message = $"🔍 عکسی با اسم «{query}» پیدا نشد." });

        var path = results[0];
        try
        {
            SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, path, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            return Task.FromResult(new ActionResult { Message = $"🖼️ والپیپر عوض شد: {Path.GetFileName(path)}" });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ActionResult { Message = $"❌ خطا: {ex.Message}" });
        }
    }

    public Task<ActionResult> ContinueAsync(string userReply) =>
        Task.FromResult(new ActionResult { Message = "نیازی به ادامه نبود." });

    private static List<string> SearchImageIndex(string query)
    {
        var results = new List<string>();
        var safeQuery = query.Replace("'", "''");
        var sql = $"""
            SELECT TOP 5 System.ItemPathDisplay
            FROM SystemIndex
            WHERE CONTAINS(System.FileName, '"{safeQuery}*"')
            AND (System.ItemType = '.jpg' OR System.ItemType = '.png' OR System.ItemType = '.jpeg')
            """;

        try
        {
            using var connection = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';");
            connection.Open();
            using var command = new OleDbCommand(sql, connection);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var path = reader.IsDBNull(0) ? null : reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(path)) results.Add(path);
            }
        }
        catch { }

        return results;
    }
}