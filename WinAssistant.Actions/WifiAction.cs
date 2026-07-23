using System.Diagnostics;

namespace WinAssistant.Actions;

public class WifiAction : IAction
{
    public string Name => "toggle_wifi";

    public async Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("state", out var state))
            return new ActionResult { Message = "❌ مشخص نیست روشن کنم یا خاموش." };

        var enable = state.Contains("on", StringComparison.OrdinalIgnoreCase) || state.Contains("روشن");

        try
        {
            var psi = new ProcessStartInfo("netsh",
                $"interface set interface \"Wi-Fi\" {(enable ? "enabled" : "disabled")}")
            {
                UseShellExecute = true,
                Verb = "runas",
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            await process!.WaitForExitAsync();

            return new ActionResult { Message = enable ? "📶 وای‌فای روشن شد." : "📴 وای‌فای خاموش شد." };
        }
        catch (Exception ex)
        {
            return new ActionResult { Message = $"❌ خطا (شاید اسم آداپتورت «Wi-Fi» نیست، یا دسترسی ادمین رد شد): {ex.Message}" };
        }
    }

    public Task<ActionResult> ContinueAsync(string userReply) =>
        Task.FromResult(new ActionResult { Message = "نیازی به ادامه نبود." });
}