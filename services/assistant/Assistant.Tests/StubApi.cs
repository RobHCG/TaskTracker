using System.Net;
using System.Net.Http.Json;

namespace Assistant.Tests;

public class StubApi : HttpMessageHandler, IHttpClientFactory
{
  private readonly Dictionary<string, (HttpStatusCode Status, object? Body)> _responses = [];

  public List<(string Request, string? Body)> Requests { get; } = [];

  public void Returns(string request, HttpStatusCode status, object? body = null) => _responses[request] = (status, body);

  public HttpClient CreateClient(string name) =>
      new(this, disposeHandler: false) { BaseAddress = new Uri($"http://{name}") };

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
  {
    var request = $"{message.Method} {message.RequestUri!.Host}{message.RequestUri.AbsolutePath}";
    var body = message.Content is null ? null : await message.Content.ReadAsStringAsync(cancellationToken);
    Requests.Add((request, body));

    if (!_responses.TryGetValue(request, out var response))
    {
      throw new InvalidOperationException($"Unexpected request: {request}");
    }

    return new HttpResponseMessage(response.Status)
    {
      Content = response.Body is null ? null : JsonContent.Create(response.Body)
    };
  }
}
