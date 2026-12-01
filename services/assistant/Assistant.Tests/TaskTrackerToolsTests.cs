using System.Net;
using System.Text.Json;
using Assistant.Api.Tools;
using Microsoft.AspNetCore.Mvc;

namespace Assistant.Tests;

public class TaskTrackerToolsTests
{
  private static readonly DateTime Now = new(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);

  private StubApi _api = null!;
  private TaskTrackerTools _tools = null!;

  [SetUp]
  public void SetUp()
  {
    _api = new StubApi();
    _tools = new TaskTrackerTools(_api);
  }

  [TearDown]
  public void TearDown() => _api.Dispose();

  [Test]
  public async Task CreateTask_ReturnsTheValidationMessage_WhenTheApiRejectsIt()
  {
    _api.Returns("POST tasks/api/tasks", HttpStatusCode.BadRequest, new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["Title"] = ["The Title field is required."] }));

    var result = await _tools.CreateTask("");

    Assert.That(result, Is.EqualTo(new ToolError("The Title field is required.")));
  }

  [Test]
  public async Task CompleteTask_KeepsTheTitleAndDescription()
  {
    _api.Returns("GET tasks/api/tasks/7", HttpStatusCode.OK, new TaskItem(7, "Buy milk", "Semi-skimmed", false, Now));
    _api.Returns("PUT tasks/api/tasks/7", HttpStatusCode.OK, new TaskItem(7, "Buy milk", "Semi-skimmed", true, Now));

    await _tools.CompleteTask(7, CancellationToken.None);

    using (Assert.EnterMultipleScope())
    {
      var body = LastBody();
      Assert.That(body.GetProperty("title").GetString(), Is.EqualTo("Buy milk"));
      Assert.That(body.GetProperty("description").GetString(), Is.EqualTo("Semi-skimmed"));
      Assert.That(body.GetProperty("isComplete").GetBoolean(), Is.True);
    }
  }

  [Test]
  public async Task CompleteTask_ReturnsAnError_WhenTheTaskDoesNotExist()
  {
    _api.Returns("GET tasks/api/tasks/999", HttpStatusCode.NotFound);

    var result = await _tools.CompleteTask(999, CancellationToken.None);

    Assert.That(result, Is.EqualTo(new ToolError("Task 999 does not exist.")));
  }

  [Test]
  public async Task DeleteTask_ReturnsAnError_WhenTheTaskDoesNotExist()
  {
    _api.Returns("DELETE tasks/api/tasks/999", HttpStatusCode.NotFound);

    var result = await _tools.DeleteTask(999, CancellationToken.None);

    Assert.That(result, Is.EqualTo(new ToolError("Task 999 does not exist.")));
  }

  private JsonElement LastBody() => JsonDocument.Parse(_api.Requests[^1].Body!).RootElement;
}
