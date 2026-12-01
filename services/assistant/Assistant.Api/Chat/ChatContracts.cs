using System.ComponentModel.DataAnnotations;

namespace Assistant.Api.Chat;

public record ChatRequest([Required] string Message, Guid? ConversationId = null);

public record ChatReply(Guid ConversationId, string Reply, IReadOnlyList<ToolCall> ToolCalls);

public record ToolCall(string Name, IDictionary<string, object?>? Arguments, object? Result);
