using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace Assistant.Api.Models;

public partial class FakeModel : IChatClient
{
  public Task<ChatResponse> GetResponseAsync(
      IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
  {
    var last = messages.Last();
    var toolResult = last.Contents.OfType<FunctionResultContent>().FirstOrDefault();

    var reply = toolResult is not null
        ? new TextContent($"Tool result: {toolResult.Result}")
        : Decide(last.Text.Trim());

    return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [reply])));
  }

  private static AIContent Decide(string message)
  {
    if (message == "list")
    {
      return Call("ListTasks");
    }

    if (message == "notifications")
    {
      return Call("ListNotifications");
    }

    if (Add().Match(message) is { Success: true } add)
    {
      return Call("CreateTask", "title", add.Groups["title"].Value);
    }

    if (Complete().Match(message) is { Success: true } complete)
    {
      return Call("CompleteTask", "id", int.Parse(complete.Groups["id"].Value));
    }

    if (Delete().Match(message) is { Success: true } delete)
    {
      return Call("DeleteTask", "id", int.Parse(delete.Groups["id"].Value));
    }

    return new TextContent("I didn't understand. Try: list, add <title>, complete <id>, delete <id> or notifications.");
  }

  private static FunctionCallContent Call(string name) => new(Guid.NewGuid().ToString(), name);

  private static FunctionCallContent Call(string name, string argument, object value) =>
      new(Guid.NewGuid().ToString(), name, new Dictionary<string, object?> { [argument] = value });

  [GeneratedRegex(@"^add (?<title>.+)$")]
  private static partial Regex Add();

  [GeneratedRegex(@"^complete (?<id>\d{1,9})$")]
  private static partial Regex Complete();

  [GeneratedRegex(@"^delete (?<id>\d{1,9})$")]
  private static partial Regex Delete();

  public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
      IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException();

  public object? GetService(Type serviceType, object? serviceKey = null) => null;

  public void Dispose() => GC.SuppressFinalize(this);
}
