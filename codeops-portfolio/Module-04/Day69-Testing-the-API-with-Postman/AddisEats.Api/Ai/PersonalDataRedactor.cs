using System.Text.RegularExpressions;

namespace AddisEats.Api.Ai;

public record Redacted(string Text, int Count);

// A complaint can be classified without knowing who wrote it. Phone numbers, emails, addresses and long numbers
// (a TeleBirr reference, a card) never leave the building.
public static class PersonalDataRedactor
{
    private static readonly (Regex Pattern, string Replacement)[] Rules =
    {
        (new Regex(@"[\w.+-]+@[\w-]+\.[\w.]+", RegexOptions.Compiled), "[email]"),
        (new Regex(@"(?<!\d)(?:\+?251|0)[\s.-]?[79](?:[\s.-]?\d){8}(?!\d)", RegexOptions.Compiled), "[phone]"),
        (new Regex(@"\b(?:kebele|woreda|house)\s*(?:no\.?|number|#)?\s*\d+", RegexOptions.Compiled | RegexOptions.IgnoreCase), "[address]"),
        (new Regex(@"(?<!\d)\d(?:[\s-]?\d){8,}(?!\d)", RegexOptions.Compiled), "[number]")
    };

    public static Redacted Redact(string text)
    {
        var count = 0;
        foreach (var (pattern, replacement) in Rules)
            text = pattern.Replace(text, _ => { count++; return replacement; });
        return new Redacted(text, count);
    }
}