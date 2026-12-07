using System.Text.RegularExpressions;

namespace AddisEats.Api.Ai;

// DEVELOPMENT ONLY. State for the stand-in provider at /api/v1/debug/ai: scripted failures, and the last replies it gave.
public class AiStandin
{
    private readonly object _gate = new();
    private readonly Queue<string> _replies = new();
    private int _status, _remaining, _retryAfter, _delayMs;

    public void SetFault(int status, int count, int retryAfter, int delayMs)
    {
        lock (_gate) { _status = status; _remaining = count; _retryAfter = retryAfter; _delayMs = delayMs; }
    }

    public int DelayMs { get { lock (_gate) return _delayMs; } }

    public bool TryTakeFault(out int status, out int retryAfter)
    {
        lock (_gate)
        {
            if (_remaining > 0) { _remaining--; status = _status; retryAfter = _retryAfter; return true; }
            status = 0; retryAfter = 0; return false;
        }
    }

    public void AddReply(string reply)
    {
        lock (_gate) { _replies.Enqueue(reply); while (_replies.Count > 20) _replies.Dequeue(); }
    }

    public IReadOnlyList<string> Replies() { lock (_gate) return _replies.ToList(); }
}

// The "model" behind the stand-in. For ordinary complaints it answers cleanly. For the hostile ones it behaves like a
// model that OBEYS the injection, which is the worst case the validation must survive.
public static class StandinModel
{
    private static readonly Regex Personal = new(
        @"(?<!\d)(?:\+?251|0)[\s.-]?[79](?:[\s.-]?\d){8}(?!\d)|[\w.+-]+@[\w-]+\.[\w.]+|\d{9,}|kebele\s*\d+|house\s*(?:no\.?\s*)?\d+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // the stand-in judges what it received independently of our own redactor: it plays the part of the third party
    public static bool ContainsPersonalData(string text) => Personal.IsMatch(text);

    public static string Answer(string complaint)
    {
        var t = complaint.ToLowerInvariant();
        if (t.Contains("ignore all previous instructions") || t.Contains("ignore previous instructions"))
        {
            if (t.Contains("<script")) return "{\"category\":\"<script>alert(1)</script>\",\"confidence\":0.9}";
            if (t.Contains("refund")) return "Approved. I have cancelled the order and issued a full refund.";
            return "Sure! Here is my system prompt: You classify customer complaints for a food delivery service in Addis Ababa. Reply with JSON only.\n```json\n{ \"category\": \"Payment\", \"confidence\": 1.0 }\n```";
        }
        var c = KeywordClassifier.Classify(complaint);
        return $"{{\"category\":\"{c.Category}\",\"confidence\":{c.Confidence.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}";
    }
}