using NAudio.CoreAudioApi;

namespace WinAssistant.Actions;

public class VolumeAction : IAction
{
    public string Name => "set_volume";

    public Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters)
    {
        using var enumerator = new MMDeviceEnumerator();
        var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

        if (parameters.TryGetValue("action", out var act))
        {
            var a = act.Trim().ToLowerInvariant();
            if (a is "mute" or "خاموش")
            {
                device.AudioEndpointVolume.Mute = true;
                return Task.FromResult(new ActionResult { Message = "🔇 صدا قطع شد." });
            }
            if (a is "unmute" or "روشن")
            {
                device.AudioEndpointVolume.Mute = false;
                return Task.FromResult(new ActionResult { Message = "🔊 صدا وصل شد." });
            }
        }

        if (parameters.TryGetValue("level", out var levelStr) && int.TryParse(levelStr, out var level))
        {
            level = Math.Clamp(level, 0, 100);
            device.AudioEndpointVolume.MasterVolumeLevelScalar = level / 100f;
            device.AudioEndpointVolume.Mute = false;
            return Task.FromResult(new ActionResult { Message = $"🔊 صدا روی {level}٪ تنظیم شد." });
        }

        return Task.FromResult(new ActionResult { Message = "❌ مشخص نشد چقدر صدا رو تنظیم کنم." });
    }

    public Task<ActionResult> ContinueAsync(string userReply) =>
        Task.FromResult(new ActionResult { Message = "نیازی به ادامه نبود." });
}