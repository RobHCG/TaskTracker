using System.ComponentModel;
using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace Assistant.Api.Tools;

public class TaskTrackerTools
{
  public const string TasksClient = "tasks";
  public const string NotificationsClient = "notifications";

  private readonly HttpClient _tasks;
  private readonly HttpClient _notifications;

  public TaskTrackerTools(IHttpClientFactory httpClientFactory)
  {
    _tasks = httpClientFactory.CreateClient(TasksClient);
    _notifications = httpClientFactory.CreateClient(NotificationsClient);
  }

  [Description("Lists every task, complete and incomplete, with its id.")]
  public async Task<object> ListTasks(CancellationToken cancellationToken)
  {
    return (await _tasks.GetFromJsonAsync<List<TaskItem>>("/api/tasks", cancellationToken))!;
  }

  [Description("Creates a task. The title can be up to 200 characters and the description up to 2000.")]
  public async Task<object> CreateTask(string title, string? description = null, CancellationToken cancellationToken = default)
  {
    var response = await _tasks.PostAsJsonAsync("/api/tasks", new { title, description }, cancellationToken);
    if (response.StatusCode == HttpStatusCode.BadRequest)
    {
      var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(cancellationToken);
      return new ToolError(string.Join(" ", problem!.Errors.Values.SelectMany(messages => messages)));
    }

    response.EnsureSuccessStatusCode();
    return (await response.Content.ReadFromJsonAsync<TaskItem>(cancellationToken))!;
  }

  [Description("Marks a task as complete.")]
  public async Task<object> CompleteTask(int id, CancellationToken cancellationToken)
  {
    var current = await _tasks.GetAsync($"/api/tasks/{id}", cancellationToken);
    if (current.StatusCode == HttpStatusCode.NotFound)
    {
      return NotFound(id);
    }

    current.EnsureSuccessStatusCode();
    var task = (await current.Content.ReadFromJsonAsync<TaskItem>(cancellationToken))!;

    var response = await _tasks.PutAsJsonAsync(
        $"/api/tasks/{id}", new { task.Title, task.Description, IsComplete = true }, cancellationToken);
    response.EnsureSuccessStatusCode();
    return (await response.Content.ReadFromJsonAsync<TaskItem>(cancellationToken))!;
  }

  [Description("Permanently deletes a task.")]
  public async Task<object> DeleteTask(int id, CancellationToken cancellationToken)
  {
    var response = await _tasks.DeleteAsync($"/api/tasks/{id}", cancellationToken);
    if (response.StatusCode == HttpStatusCode.NotFound)
    {
      return NotFound(id);
    }

    response.EnsureSuccessStatusCode();
    return $"Task {id} was deleted.";
  }

  [Description("Lists notifications of completed tasks, newest first. One can take a few seconds to appear after a task is completed.")]
  public async Task<object> ListNotifications(CancellationToken cancellationToken)
  {
    return (await _notifications.GetFromJsonAsync<List<TaskNotification>>("/api/notifications", cancellationToken))!;
  }

  private static ToolError NotFound(int id) => new($"Task {id} does not exist.");
}
