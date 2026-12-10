using System.Text.Json;
using AddisEats.Api.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Controllers;

public class ParseRequest { public string Raw { get; set; } = ""; }

// Development only: an OpenAI-compatible stand-in provider, and tools to produce test evidence.
// Returns 404 everywhere else and is not in Swagger.
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/v1/debug/ai")]
public partial class DebugAiController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly AiUsage _usage;
    private readonly AiStandin _standin;
    private readonly ComplaintStore _store;
    private readonly IOptionsMonitor<AiOptions> _options;

    public DebugAiController(IWebHostEnvironment env, AiUsage usage, AiStandin standin, ComplaintStore store, IOptionsMonitor<AiOptions> options)
    {
        _env = env; _usage = usage; _standin = standin; _store = store; _options = options;
    }

    private bool Dev => _env.IsDevelopment();

    // POST /api/v1/debug/ai/v1/chat/completions : the provider the client talks to in development
    [HttpPost("v1/chat/completions")]
    public async Task<IActionResult> Chat([FromBody] JsonElement body, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        if (_standin.DelayMs > 0) await Task.Delay(_standin.DelayMs, ct);
        if (_standin.TryTakeFault(out var status, out var retryAfter))
        {
            if (retryAfter > 0) Response.Headers.RetryAfter = retryAfter.ToString();
            return StatusCode(status, new { error = new { message = "simulated provider failure" } });
        }

        var user = UserContent(body);
        var complaint = Between(user, "<complaint>", "</complaint>");
        if (StandinModel.ContainsPersonalData(complaint)) _usage.RecordPersonalDataSeen();

        var reply = StandinModel.Answer(complaint);
        _standin.AddReply(reply);
        var promptTokens = (user.Length + 450) / 4;
        var completionTokens = reply.Length / 4 + 1;
        return Ok(new
        {
            id = "standin-" + Guid.NewGuid().ToString("N"),
            model = "standin-small",
            choices = new[] { new { index = 0, message = new { role = "assistant", content = reply }, finish_reason = "stop" } },
            usage = new { prompt_tokens = promptTokens, completion_tokens = completionTokens, total_tokens = promptTokens + completionTokens }
        });
    }

    // make the next `count` calls fail with `status` (and a Retry-After), or answer slowly
    [HttpPost("faults")]
    public IActionResult Faults(int status, int count, int retryAfter, int delayMs)
    {
        if (!Dev) return NotFound();
        _standin.SetFault(status, count, retryAfter, delayMs);
        return NoContent();
    }

    [HttpGet("state")]
    public IActionResult State()
    {
        if (!Dev) return NotFound();
        var o = _options.CurrentValue;
        var provider = Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var u) ? u.Authority : "(none)";
        return Ok(new
        {
            provider,
            model = o.Model,
            usage = new { calls = _usage.Calls, promptTokens = _usage.PromptTokens, completionTokens = _usage.CompletionTokens, personalDataSeen = _usage.PersonalDataSeen },
            complaints = _store.Views()
        });
    }

    [HttpGet("replies")]
    public IActionResult Replies()
    {
        if (!Dev) return NotFound();
        return Ok(_standin.Replies());
    }

    // run a raw model reply through the validation, to show how each hand-made bad reply is handled
    [HttpPost("parse")]
    public IActionResult Parse([FromBody] ParseRequest request)
    {
        if (!Dev) return NotFound();
        try
        {
            var r = ModelOutput.Parse(request.Raw);
            return r.IsSuccess
                ? Ok(new { outcome = "ok", category = r.Value!.Category.ToString(), confidence = r.Value.Confidence })
                : Ok(new { outcome = "failed", code = r.Error!.Code });
        }
        catch (Exception ex) { return Ok(new { outcome = "exception", type = ex.GetType().Name }); }
    }

    private static string UserContent(JsonElement body)
    {
        var last = "";
        if (body.TryGetProperty("messages", out var messages) && messages.ValueKind == JsonValueKind.Array)
            foreach (var m in messages.EnumerateArray())
                if (m.TryGetProperty("role", out var role) && role.GetString() == "user" && m.TryGetProperty("content", out var c))
                    last = c.GetString() ?? "";
        return last;
    }

    private static string Between(string s, string a, string b)
    {
        var i = s.IndexOf(a, StringComparison.Ordinal);
        var j = s.LastIndexOf(b, StringComparison.Ordinal);
        return i >= 0 && j > i ? s[(i + a.Length)..j] : s;
    }
}