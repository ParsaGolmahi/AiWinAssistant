using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WinAssistant.Actions;

public class PowerAction : IAction
{
    public string Name => "power_control";
    private string? _pendingCommand;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();

    public Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("action", out var action))
            return Task.FromResult(new ActionResult { Message = "❌ مشخص نیست چیکار کنم." });

        var a = action.Trim().ToLowerInvariant();

        if (a is "lock" or "قفل")
        {
            LockWorkStation();
            return Task.FromResult(new ActionResult { Message = "🔒 صفحه قفل شد." });
        }

        var label = a is "shutdown" or "خاموش" ? "خاموش کردن سیستم"
                  : a is "restart" or "ری‌استارت" ? "ری‌استارت سیستم"
                  : null;

        if (label is null)
            return Task.FromResult(new ActionResult { Message = "❌ این دستور رو نمی‌شناسم." });

        _pendingCommand = a is "shutdown" or "خاموش" ? "shutdown" : "restart";

        return Task.FromResult(new ActionResult
        {
            Message = $"⚠️ مطمئنی می‌خوای {label} رو انجام بدم؟ (بله / خیر)",
            NeedsFollowUp = true
        });
    }

    public Task<ActionResult> ContinueAsync(string userReply)
    {
        var confirmed = userReply.Contains("بله") || userReply.Contains("آره") ||
                         userReply.Contains("yes", StringComparison.OrdinalIgnoreCase);
        var command = _pendingCommand;
        _pendingCommand = null;

        if (!confirmed)
            return Task.FromResult(new ActionResult { Message = "باشه، لغو شد." });

        try
        {
            var args = command == "shutdown" ? "/s /t 5" : "/r /t 5";
            Process.Start(new ProcessStartInfo("shutdown", args) { CreateNoWindow = true, UseShellExecute = false });
            return Task.FromResult(new ActionResult { Message = "✅ باشه، تا ۵ ثانیه دیگه انجام می‌شه." });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ActionResult { Message = $"❌ خطا: {ex.Message}" });
        }
    }
}