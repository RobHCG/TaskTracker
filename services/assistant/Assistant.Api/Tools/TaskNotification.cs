namespace Assistant.Api.Tools;

public record TaskNotification(int TaskId, string TaskTitle, DateTime CompletedAt, DateTime NotifiedAt);
