using WinAssistant.AI;
using WinAssistant.Actions;

namespace WinAssistant.Core;

public class CommandRouter
{
    private readonly Dictionary<string, IAction> _actions;
    private IAction? _pendingAction;

    public bool IsAwaitingFollowUp => _pendingAction is not null;

    public CommandRouter(IEnumerable<IAction> actions)
    {
        _actions = actions.ToDictionary(a => a.Name, a => a);
    }

    // وقتی کاربر داره به یه سوال قبلی جواب می‌ده (نه یه دستور جدید)
    public async Task<string> ContinueAsync(string userReply)
    {
        if (_pendingAction is null)
            return "چیزی برای ادامه دادن نبود.";

        var result = await _pendingAction.ContinueAsync(userReply);
        if (!result.NeedsFollowUp)
            _pendingAction = null;

        return result.Message;
    }

    public async Task<string> RouteAsync(Intent intent)
    {
        if (intent.Action == "chat")
        {
            return intent.Params.TryGetValue("response", out var response)
                ? response
                : "متوجه نشدم.";
        }

        if (_actions.TryGetValue(intent.Action, out var action))
        {
            var result = await action.ExecuteAsync(intent.Params);
            if (result.NeedsFollowUp)
                _pendingAction = action;

            return result.Message;
        }

        return $"❌ اکشن '{intent.Action}' شناخته‌شده نیست.";
    }
}