using Base.Ui;
using Purchases.Logic;

namespace Purchases.Things;

/// <summary>The small parts the pages of the things share: money as text, the state as a badge, the importance as dots.</summary>
internal static class ThingViews
{
    /// <summary>An amount in the language of the page: "1.290 €" or "1.290,50 €", with "ca." in front of a guess. The euro sign and the number never break apart.</summary>
    public static void Money(ref Html h, long cents, bool approx = false)
    {
        if (approx) { h.T("money.approx"); h.Text(" "); }
        h.Text(Fmt.Number(ref h, cents / 100.0, cents % 100 == 0 ? 0 : 2) + " €");
    }

    public static string StateKey(string state)
    {
        if (state == ThingState.Chosen) return "thing.state.chosen";
        if (state == ThingState.Bought) return "thing.state.bought";
        if (state == ThingState.Dropped) return "thing.state.dropped";
        return "thing.state.idea";
    }

    public static string StateKind(string state)
    {
        if (state == ThingState.Chosen) return "accent";
        if (state == ThingState.Bought) return "ok";
        if (state == ThingState.Dropped) return "no";
        return "";
    }

    public static string OffersKey(int n)
    {
        if (n == 0) return "thing.offers.none";
        if (n == 1) return "thing.offers.one";
        return "thing.offers.other";
    }

    public static string ImportanceKey(int importance)
    {
        if (importance >= 3) return "thing.importance.3";
        if (importance == 2) return "thing.importance.2";
        return "thing.importance.1";
    }

    /// <summary>Three dots, as many filled as the importance (1 to 3); a screen reader reads the words.</summary>
    public static void Dots(ref Html h, int importance)
    {
        h.Open(Tag.Span); h.Class("imp"u8); h.AttrT(Attr.AriaLabel, ImportanceKey(importance)); h.AttrT(Attr.Title, ImportanceKey(importance));
        for (var i = 1; i <= 3; i++) { h.Open(Tag.I); if (i <= importance) h.Class("on"u8); h.Close(Tag.I); }
        h.Close(Tag.Span);
    }

    /// <summary>The choice of an importance for a form.</summary>
    public static Choice[] ImportanceChoices() => [new("1", "thing.importance.1"), new("2", "thing.importance.2"), new("3", "thing.importance.3")];

    public static int ImportanceOf(string? posted) => int.TryParse(posted, out var n) ? n : 0;
    public static int QuantityOf(string? posted) => int.TryParse(posted, out var n) ? n : 0;
    public static Guid? RoomOf(string? posted) => Guid.TryParse(posted, out var g) ? g : null;
}
