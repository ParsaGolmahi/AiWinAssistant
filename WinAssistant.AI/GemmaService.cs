using System.Text;
using System.Text.RegularExpressions;
using LLama;
using LLama.Common;

namespace WinAssistant.AI;

public class GemmaService : IDisposable
{
    private readonly LLamaWeights _model;
    private readonly LLamaContext _context;
    private readonly InteractiveExecutor _executor;
    private readonly string _systemPrompt =
    """
    You are a Windows assistant.
    Always answer with ONE JSON object.

    Actions:

    chat
    search_file
    open_app
    set_volume
    power_control
    set_brightness
    toggle_wifi
    set_wallpaper

    Examples:

    User: "سیستم رو خاموش کن"
    Response: {"action": "power_control", "params": {"action": "shutdown"}}

    User: "سیستم رو ریستارت کن"
    Response: {"action": "power_control", "params": {"action": "restart"}}

    کروم رو باز کن
    {"action":"open_app","params":{"name":"chrome"}}

    User: "وای فای رو روشن کن"
    Response: {"action": "toggle_wifi", "params": {"state": "on"}}

    User: "پوشه ایما رو باز کن"
    Response: {"action": "search_file", "params": {"query": "ایما", "type": "folder"}}

    User: "سلام"
    Response: {"action": "chat", "params": {"response": "سلام! چطور می‌تونم کمکت کنم؟"}}

    User: "فایل رزومه رو باز کن"
    Response: {"action": "search_file", "params": {"query": "رزومه", "type": "file"}}
    
    Output JSON only.
    """;
    // تاریخچه پیام‌ها را خودمان نگه می‌داریم (برای حفظ مکالمه)
    private readonly List<(string Role, string Content)> _history = new();

    public GemmaService(string modelPath)
    {
        var parameters = new ModelParams(modelPath)
        {
            ContextSize = 4096,
            GpuLayerCount = 0
        };

        _model = LLamaWeights.LoadFromFile(parameters);
        _context = _model.CreateContext(parameters);
        _executor = new InteractiveExecutor(_context);

        // اضافه کردن پیام سیستم به تاریخچه
        _history.Add(("system", _systemPrompt));
    }

    public async Task<string> AskAsync(string userInput)
    {
        // اضافه کردن پیام کاربر به تاریخچه
        _history.Add(("user", userInput));

        // ساخت پرامپت با قالب Gemma
        var prompt = BuildPrompt();

        var inferenceParams = new InferenceParams
        {
            MaxTokens = 1024,
            AntiPrompts = ["<end_of_turn>"], // توکن پایان
        };

        var response = new StringBuilder();
        await foreach (var text in _executor.InferAsync(prompt, inferenceParams))
        {
            response.Append(text);
        }

        var raw = response.ToString();
        var cleaned = CleanResponse(raw);

        // اگر پاسخ خالی نبود، به عنوان پاسخ مدل به تاریخچه اضافه می‌شود
        if (!string.IsNullOrWhiteSpace(cleaned))
        {
            _history.Add(("model", cleaned));
        }

        return string.IsNullOrWhiteSpace(cleaned) ? "(جواب خالی برگشت، دوباره امتحان کن)" : cleaned;
    }

    private string BuildPrompt()
    {
        var sb = new StringBuilder();
        sb.Append("<bos>"); // شروع کل مکالمه (اختیاری اما توصیه می‌شود)

        foreach (var (role, content) in _history)
        {
            sb.Append($"<start_of_turn>{role}\n{content}<end_of_turn>\n");
        }

        // در نهایت، شروع نقش مدل (برای تولید پاسخ)
        sb.Append("<start_of_turn>model\n");
        return sb.ToString();
    }

    private static string CleanResponse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var cleaned = raw;

        // 1. حذف توکن <end_of_turn> (اگر به عنوان بخشی از پاسخ آمده باشد)
        cleaned = Regex.Replace(cleaned, @"<end_of_turn>", "");

        // 2. حذف بخش thought (اگر کامل باشد)
        cleaned = Regex.Replace(
            cleaned,
            @"<\|channel>thought.*?<channel\|>",
            "",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);

        // 3. حذف توکن‌های خاص دیگر
        cleaned = Regex.Replace(cleaned, @"<\|channel>", "");
        cleaned = Regex.Replace(cleaned, @"<channel\|>", "");
        cleaned = Regex.Replace(cleaned, @"<\|[^>\s]*>", "");
        cleaned = Regex.Replace(cleaned, @"<[^>\s]*\|>", "");

        // 4. بریدن هر چیزی بعد از "User:" یا "کاربر:" (اگر مدل آن‌ها را تولید کند)
        var match = Regex.Match(cleaned, @"(User:|کاربر:)", RegexOptions.IgnoreCase);
        if (match.Success)
            cleaned = cleaned[..match.Index];

        // 5. حذف خطوط خالی اضافی و فاصله‌های اضافی
        cleaned = Regex.Replace(cleaned, @"\n{2,}", "\n").Trim();

        return cleaned;
    }

    public void Dispose()
    {
        _context?.Dispose();
        _model?.Dispose();
    }
}