using Anthropic;
using Assistant.Api.Chat;
using Assistant.Api.Models;
using Assistant.Api.Tools;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient(TaskTrackerTools.TasksClient, client =>
  client.BaseAddress = new Uri(builder.Configuration["Services:Tasks"]!));
builder.Services.AddHttpClient(TaskTrackerTools.NotificationsClient, client =>
  client.BaseAddress = new Uri(builder.Configuration["Services:Notifications"]!));
builder.Services.AddSingleton<TaskTrackerTools>();
builder.Services.AddSingleton<IChatClient>(_ => builder.Configuration["Model"] switch
{
  "fake" => new FakeModel(),
  var model => new AnthropicClient().AsIChatClient(model, defaultMaxOutputTokens: 16000)
});
builder.Services.AddSingleton<ChatService>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

app.MapControllers();

app.Run();
