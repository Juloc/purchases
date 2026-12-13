using System.Globalization;
using Base.Core;
using Purchases.Logic;

namespace Purchases.Things;

/// <summary>What the forms check, once, for the create and the update (FORM-02: every wrong field is named at once).</summary>
internal static class Input
{
    public static (string Title, string Note, int Importance, int Quantity, Validator Check) Thing(string title, string note, int importance, int quantity)
    {
        var v = new Validator();
        return (v.Text("title", title, 200), v.OptionalText("note", note, 4000, multiline: true), v.Int("importance", importance, 1, 3), v.Int("quantity", quantity, 1, 999), v);
    }

    public static (string Title, string Url, long? PriceCents, string Note, Validator Check) Offer(string title, string url, string price, string note)
    {
        var v = new Validator();
        var t = v.Text("title", title, 200);
        var u = v.OptionalText("url", url, 1000).Trim();
        // only a web address is kept: the link is shown and followed by the person, never fetched (no outbound call in W1)
        if (u.Length > 0 && !(Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")) v.Fail("url", Validator.NotValid);
        long? cents = null;
        if (!string.IsNullOrWhiteSpace(price)) { if (Money.TryParse(price, out var c)) cents = c; else v.Fail("price", Validator.NotValid); }
        return (t, u, cents, v.OptionalText("note", note, 2000, multiline: true), v);
    }

    public static (long Cents, DateOnly Day, Validator Check) Bought(string paid, string day)
    {
        var v = new Validator();
        long cents = 0; DateOnly d = default;
        if (string.IsNullOrWhiteSpace(paid)) v.Fail("paid", Validator.Required);
        else if (!Money.TryParse(paid, out cents)) v.Fail("paid", Validator.NotValid);
        if (string.IsNullOrWhiteSpace(day)) v.Fail("day", Validator.Required);
        else if (!DateOnly.TryParseExact(day.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) v.Fail("day", Validator.NotValid);
        return (cents, d, v);
    }
}
