namespace Assistant.Api.Tools;

public record TaskItem(int Id, string Title, string? Description, bool IsComplete, DateTime CreatedAt);
