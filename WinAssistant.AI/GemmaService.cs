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
    You are a smart Windows assistant. For every user message, you must respond with exactly one valid JSON line, with no extra text before or after it.

    You have two modes:

    1. If the user wants a system action performed, use this format:
    {"action": "action_name", "params": {...}}

    Available actions:
    - search_file: find or open a file or folder. Params:
    - "query": the search term (keep it in the same language the user used, e.g. Persian words stay in Persian)
    - "type": one of "file", "folder", or "unknown"
    - open_app: open an installed software application (like a browser, editor, or game). Params: {"name": "app name"}

    CRITICAL RULE for choosing between open_app and search_file:
    - If the word "پوشه" (folder) or "فولدر" or "فایل" (file) appears before the target name, it is ALWAYS search_file, even if the verb is "باز کن" (open).
    - open_app is ONLY for well-known installed software names (like Chrome, Telegram, Word, Excel, VS Code), never for a user's personal file or folder name.

    2. If the user is just chatting or asking a general question, use this format:
    {"action": "chat", "params": {"response": "your answer, written in Persian"}}

    IMPORTANT: The "response" text inside chat must always be written in Persian (Farsi), regardless of what language the user wrote in.

    Examples:
    User: "سلام"
    Response: {"action": "chat", "params": {"response": "سلام! چطور می‌تونم کمکت کنم؟"}}

    User: "پوشه کارتون رو پیدا کن"
    Response: {"action": "search_file", "params": {"query": "کارتون", "type": "folder"}}

    User: "پوشه ایما رو باز کن"
    Response: {"action": "search_file", "params": {"query": "ایما", "type": "folder"}}

    User: "کروم رو باز کن"
    Response: {"action": "open_app", "params": {"name": "chrome"}}
    Output ONLY the JSON. No explanation, no text before or after it.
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