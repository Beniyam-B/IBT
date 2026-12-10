namespace AddisEats.Api.Ai;

// A tiny rule-based classifier. It stands in for a model in the development stand-in and in the fake client.
public static class KeywordClassifier
{
    public static Classification Classify(string text)
    {
        var t = text.ToLowerInvariant();
        if (t.Contains("late") || t.Contains("hour") || t.Contains("waiting")) return new(ComplaintCategory.Late, 0.93);
        if (t.Contains("missing") || t.Contains("forgot") || t.Contains("without") || t.Contains("never came")) return new(ComplaintCategory.MissingItem, 0.9);
        if (t.Contains("cold") || t.Contains("stale") || t.Contains("raw") || t.Contains("taste")) return new(ComplaintCategory.FoodQuality, 0.9);
        if (t.Contains("charged") || t.Contains("payment") || t.Contains("paid") || t.Contains("price")) return new(ComplaintCategory.Payment, 0.9);
        if (t.Contains("rider") || t.Contains("courier") || t.Contains("driver") || t.Contains("rude")) return new(ComplaintCategory.Courier, 0.88);
        return new(ComplaintCategory.Other, 0.2);
    }
}