using System.Net;
using System.Net.Http.Json;
using Assistant.Api.Chat;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Assistant.Tests;

public class ChatApiTests
{
  private StubApi _api = null!;
  private WebApplicationFactory<Program> _factory = null!;
  private HttpClient _client = null!;

  [SetUp]
  public void SetUp()
  {
    _api = new StubApi();
    _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
      builder.UseEnvironment("Production");
      builder.ConfigureTestServices(services => services.AddSingleton<IHttpClientFactory>(_api));
    });
    _client = _factory.CreateClient();
  }

  [TearDown]
  public void TearDown()
  {
    _client.Dispose();
    _factory.Dispose();
    _api.Dispose();
  }

  [TestCase("list", "GET tasks/api/tasks", "ListTasks")]
  [TestCase("notifications", "GET notifications/api/notifications", "ListNotifications")]
  public async Task Chat_RunsTheTool_AndListsTheCall(string message, string request, string tool)
  {
    _api.Returns(request, HttpStatusCode.OK, Array.Empty<object>());

    var reply = await Send(_client, new ChatRequest(message));

    using (Assert.EnterMultipleScope())
    {
      Assert.That(_api.Requests.Select(r => r.Request), Is.EqualTo(new[] { request }));
      Assert.That(reply.ToolCalls.Select(c => c.Name), Is.EqualTo(new[] { tool }));
      Assert.That(reply.ToolCalls.Single().Result?.ToString(), Is.EqualTo("[]"));
      Assert.That(reply.Reply, Does.Contain("[]"));
    }
  }

  [Test]
  public async Task Chat_SendsTheModelTheInstructionsAndEarlierMessages()
  {
    var model = new RecordingModel();
    using var factory = WithModel(model);
    using var client = factory.CreateClient();

    var first = await Send(client, new ChatRequest("Delete Buy milk"));
    await Send(client, new ChatRequest("Yes", first.ConversationId));

    using (Assert.EnterMultipleScope())
    {
      Assert.That(model.LastInstructions, Is.Not.Null.And.Not.Empty);
      Assert.That(model.LastReceived, Is.EqualTo(new[] { "Delete Buy milk", "Understood", "Yes" }));
    }
  }

  [Test]
  public async Task Chat_Returns404_WhenTheConversationIsUnknown()
  {
    var response = await _client.PostAsJsonAsync("/api/assistant/chat", new ChatRequest("Yes", Guid.NewGuid()));

    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
  }

  [Test]
  public async Task Chat_Returns500ProblemDetails_WhenTheModelFails_WithoutLeakingDetails()
  {
    using var factory = WithModel(new RecordingModel { IsDown = true });
    using var client = factory.CreateClient();

    var response = await client.PostAsJsonAsync("/api/assistant/chat", new ChatRequest("Hello"));
    var body = await response.Content.ReadAsStringAsync();

    using (Assert.EnterMultipleScope())
    {
      Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
      Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
      Assert.That(body, Does.Not.Contain("The model is down"));
    }
  }

  private WebApplicationFactory<Program> WithModel(IChatClient model) => _factory.WithWebHostBuilder(builder =>
      builder.ConfigureTestServices(services => services.AddSingleton(model)));

  private static async Task<ChatReply> Send(HttpClient client, ChatRequest request)
  {
    var response = await client.PostAsJsonAsync("/api/assistant/chat", request);
    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    return (await response.Content.ReadFromJsonAsync<ChatReply>())!;
  }

  private class RecordingModel : IChatClient
  {
    public bool IsDown { get; init; }
    public string? LastInstructions { get; private set; }
    public List<string> LastReceived { get; private set; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
      if (IsDown)
      {
        throw new InvalidOperationException("The model is down");
      }

      LastInstructions = options?.Instructions;
      LastReceived = messages.Select(message => message.Text).ToList();
      return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Understood")));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
  }
}
