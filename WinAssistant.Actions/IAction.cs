namespace WinAssistant.Actions;

public class ActionResult
{
    public string Message { get; set; } = "";
    public bool NeedsFollowUp { get; set; }
}

public interface IAction
{
    string Name { get; }
    Task<ActionResult> ExecuteAsync(Dictionary<string, string> parameters);

    // برای وقتی که اکشن سوالی پرسیده و منتظر جواب کاربره
    Task<ActionResult> ContinueAsync(string userReply);
}