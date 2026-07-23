using System.Text.Json;
using System.Text.RegularExpressions;

namespace WinAssistant.AI;

public static class IntentParser
{
    public static Intent? TryParse(string rawModelOutput)
    {
        // پیدا کردن اولین { و آخرین } چون مدل ممکنه یه چیز اضافه دور JSON بذاره
        var match = Regex.Match(rawModelOutput, @"\{.*\}", RegexOptions.Singleline);
        if (!match.Success)
            return null;

        try
        {
            var json = match.Value;
            var intent = JsonSerializer.Deserialize<Intent>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            return intent;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}