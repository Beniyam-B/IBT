using System.Net;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Notifications;

public record RenderedEmail(string Html, string Text);

// Templates are content, not code: one file per language, with the culture in the file name.
public class TemplateRenderer
{
    private static readonly Regex Placeholder = new(@"\{\{(\w+)\}\}", RegexOptions.Compiled);
    private static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "Notifications", "Templates");

    public RenderedEmail RenderEmail(string name, string culture, IReadOnlyDictionary<string, string> values) => new(
        Fill(Load(name, culture, "html"), values, v => WebUtility.HtmlEncode(v)),   // every value is encoded as it enters HTML
        Fill(Load(name, culture, "txt"), values, v => Clean.Text(v)));   // text part: strip markup, never encode

    public string RenderSms(string name, string culture, IReadOnlyDictionary<string, string> values) =>
        Fill(Load(name, culture, "sms"), values, v => Clean.Text(v)).Trim();

    private static string Load(string name, string culture, string ext)
    {
        if (!Regex.IsMatch(culture, "^[a-z]{2}$")) culture = "en";
        var path = Path.Combine(Dir, $"{name}.{culture}.{ext}");
        if (!File.Exists(path)) path = Path.Combine(Dir, $"{name}.en.{ext}");
        return File.ReadAllText(path);
    }

    private static string Fill(string template, IReadOnlyDictionary<string, string> values, Func<string, string> encode) =>
        Placeholder.Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var v)
            ? encode(v)
            : throw new InvalidOperationException($"Template placeholder '{m.Groups[1].Value}' has no value."));
}