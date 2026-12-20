using AddisEats.Api.Ai;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugAiController
{
    // shows what the redactor would send for a given text
    [HttpGet("redact")]
    public IActionResult Redact(string text)
    {
        if (!Dev) return NotFound();
        var r = PersonalDataRedactor.Redact(text);
        return Ok(new { before = text.Length, after = r.Text.Length, removed = r.Count, text = r.Text });
    }
}