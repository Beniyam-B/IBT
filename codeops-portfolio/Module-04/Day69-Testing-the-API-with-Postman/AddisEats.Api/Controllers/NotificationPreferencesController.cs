using AddisEats.Api.Auth;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Controllers;

public class PreferenceDto
{
    [Required] public bool? Email { get; set; }
    [Required] public bool? Sms { get; set; }
}

/// <summary>Which optional order messages a user wants. Order placed and order cancelled are always sent.</summary>
[ApiController]
[Route("api/v1/notification-preferences")]
[Tags("Notifications")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), 401)]
public class NotificationPreferencesController(PreferenceStore store, UserStore users) : ControllerBase
{
    /// <summary>The caller's optional preferences, and the kinds that cannot be switched off.</summary>
    /// <response code="200">Each optional kind with its email and SMS switches (both on by default), and the always-sent kinds.</response>
    [HttpGet]
    public IActionResult GetMine()
    {
        var me = Caller.Find(User, users);
        if (me is null) return Unauthorized();
        var optional = PreferenceStore.Optional.Select(k => { var p = store.Get(me.Id, k); return new { kind = k, email = p.Email, sms = p.Sms }; });
        return Ok(new { optional, alwaysSent = PreferenceStore.Transactional });
    }

    /// <summary>Switch email or SMS on or off for one optional kind.</summary>
    /// <response code="200">The saved preference.</response>
    /// <response code="404">NOTIFICATION_KIND_NOT_FOUND: that kind does not exist.</response>
    /// <response code="409">NOTIFICATION_NOT_OPTIONAL: transactional messages cannot be switched off.</response>
    [HttpPut("{kind}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public IActionResult Set(string kind, [FromBody] PreferenceDto dto)
    {
        var me = Caller.Find(User, users);
        if (me is null) return Unauthorized();
        if (PreferenceStore.Transactional.Contains(kind))
            return Fail(409, "NOTIFICATION_NOT_OPTIONAL", "This message is transactional and cannot be switched off.");
        if (!PreferenceStore.Optional.Contains(kind))
            return Fail(404, "NOTIFICATION_KIND_NOT_FOUND", "That notification kind does not exist.");

        store.Set(me.Id, kind, dto.Email!.Value, dto.Sms!.Value);
        return Ok(new { kind, email = dto.Email, sms = dto.Sms });
    }

    private ObjectResult Fail(int status, string code, string title)
    {
        var pd = new ProblemDetails
        {
            Type = "https://addiseats.et/errors/" + code.ToLowerInvariant().Replace('_', '-'),
            Title = title,
            Status = status,
            Instance = Request.Path
        };
        pd.Extensions["code"] = code;
        pd.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return new ObjectResult(pd) { StatusCode = status };
    }
}