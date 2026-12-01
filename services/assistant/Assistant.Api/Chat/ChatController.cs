using Microsoft.AspNetCore.Mvc;

namespace Assistant.Api.Chat;

[ApiController]
[Route("api/assistant/chat")]
public class ChatController : ControllerBase
{
  private readonly ChatService _chatService;

  public ChatController(ChatService chatService)
  {
    _chatService = chatService;
  }

  [HttpPost]
  public async Task<ActionResult<ChatReply>> Send(ChatRequest request, CancellationToken cancellationToken)
  {
    var reply = await _chatService.SendAsync(request, cancellationToken);
    if (reply is null)
    {
      return NotFound();
    }

    return Ok(reply);
  }
}
