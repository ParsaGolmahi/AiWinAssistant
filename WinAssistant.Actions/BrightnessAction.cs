using System.Management;

namespace WinAssistant.Actions;

public class BrightnessAction : IAction
{
    public string Name => "set_brightness";

    public Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        if (!parameters.TryGetValue("level", out var levelStr) || !int.TryParse(levelStr, out var level))
            return Task.FromResult(new ActionResult { Message = "❌ مقدار روشنایی مشخص نشده." });

        level = Math.Clamp(level, 0, 100);

        try
        {
            var scope = new ManagementScope("root\\WMI");
            using var searcher = new ManagementObjectSearcher(scope, new SelectQuery("WmiMonitorBrightnessMethods"));
            foreach (ManagementObject mo in searcher.Get())
                mo.InvokeMethod("WmiSetBrightness", new object[] { 1, (byte)level });

            return Task.FromResult(new ActionResult { Message = $"💡 روشنایی روی {level}٪ تنظیم شد." });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ActionResult
            {
                Message = $"❌ نتونستم روشنایی رو عوض کنم (شاید مانیتور خارجیه، یا لپ‌تاپ نیستی): {ex.Message}"
            });
        }
    }

    public Task<ActionResult> ContinueAsync(string userReply) =>
        Task.FromResult(new ActionResult { Message = "نیازی به ادامه نبود." });
}