using System.Collections.Concurrent;
using Assistant.Api.Tools;
using Microsoft.Extensions.AI;

namespace Assistant.Api.Chat;

public class ChatService
{
  private const string Instructions =
      "You are the TaskTracker assistant. You help the user manage their tasks, using the tools. " +
      "Before deleting a task, say which task you will delete and wait for the user to confirm.";

  private readonly IChatClient _model;
  private readonly ChatOptions _options;
  private readonly ConcurrentDictionary<Guid, List<ChatMessage>> _conversations = [];

  public ChatService(IChatClient model, TaskTrackerTools tools)
  {
    _model = model.AsBuilder().UseFunctionInvocation().Build();
    _options = new ChatOptions
    {
      Instructions = Instructions,
      Tools =
      [
        AIFunctionFactory.Create(tools.ListTasks),
        AIFunctionFactory.Create(tools.CreateTask),
        AIFunctionFactory.Create(tools.CompleteTask),
        AIFunctionFactory.Create(tools.DeleteTask),
        AIFunctionFactory.Create(tools.ListNotifications)
      ]
    };
  }

  public async Task<ChatReply?> SendAsync(ChatRequest request, CancellationToken cancellationToken)
  {
    var conversationId = request.ConversationId ?? Guid.NewGuid();
    List<ChatMessage> history = [];
    if (request.ConversationId is not null && !_conversations.TryGetValue(conversationId, out history!))
    {
      return null;
    }

    List<ChatMessage> messages = [.. history, new ChatMessage(ChatRole.User, request.Message)];
    var response = await _model.GetResponseAsync(messages, _options, cancellationToken);
    _conversations[conversationId] = [.. messages, .. response.Messages];

    var run = new ModelRun(
        response.ModelId, response.FinishReason?.Value, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
    return new ChatReply(conversationId, response.Text, ToolCalls(response), run);
  }

  private static List<ToolCall> ToolCalls(ChatResponse response)
  {
    var contents = response.Messages.SelectMany(message => message.Contents).ToList();
    var results = contents.OfType<FunctionResultContent>().ToDictionary(result => result.CallId);

    return contents.OfType<FunctionCallContent>()
        .Select(call => new ToolCall(call.Name, call.Arguments, results.GetValueOrDefault(call.CallId)?.Result))
        .ToList();
  }
}
