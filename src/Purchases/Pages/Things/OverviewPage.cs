using Base.Ui;
using Purchases.Logic;

namespace Purchases.Things;

/// <summary>
/// The overview, the app's start (mockup 1): the money card (still open, already bought), the filter Offen / Gekauft / Alle, and the things grouped by room with an icon tile, title, state, offers, price and importance.
/// A row is a link to the thing's page. One service call (<see cref="ReadOverview"/>); the filter lives in the address (<c>?show=</c>), so it works without script and shows the same after a reload.
/// </summary>
[Page("/", "items.read")]
public sealed class OverviewPage(ReadOverview read) : Page
{
    private Overview _view = new([], default, new(0, 0, 0));
    private string _filter = "open";
    private bool _canWrite;

    public override async ValueTask Load(PageContext c)
    {
        _canWrite = c.Allows("items.write");
        _filter = (c.Query("show") is "all" or "bought") ? c.Query("show")! : "open";
        var result = await c.Run(read, new OverviewQuery(_filter));
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _view = result.Value;
    }

    private sealed class MoneyCard(Totals total) : IComponent
    {
        public void Write(ref Html h)
        {
            h.Open(Tag.Section); h.Class("card"u8); h.Class("pad"u8); h.Class("money"u8);
            h.Open(Tag.Div); h.Class("money-main"u8);
            h.Open(Tag.P); h.Class("muted"u8); h.T("money.open"); h.Close(Tag.P);
            h.Open(Tag.P); h.Class("money-big"u8); ThingViews.Money(ref h, total.OpenCents, total.OpenApprox); h.Close(Tag.P);
            h.Close(Tag.Div);
            h.Open(Tag.P); h.Class("money-line"u8); h.Open(Tag.Span); h.T("money.bought"); h.Close(Tag.Span); h.Open(Tag.B); ThingViews.Money(ref h, total.BoughtCents); h.Close(Tag.B); h.Close(Tag.P);
            h.Close(Tag.Section);
        }
    }

    private sealed class RoomGroups(IReadOnlyList<RoomSection> sections) : IComponent
    {
        public void Write(ref Html h)
        {
            var n = 0;
            foreach (var s in sections)
            {
                h.Open(Tag.Section); h.Class("room"u8);
                h.Open(Tag.Div); h.Class("room-head"u8);
                h.Open(Tag.H2); if (s.RoomId is null) h.T("room.none"); else h.Text(s.Name); h.Close(Tag.H2);
                h.Open(Tag.Span); h.Class("muted"u8); ThingViews.Money(ref h, s.Totals.OpenCents, s.Totals.OpenApprox); h.Close(Tag.Span);
                h.Close(Tag.Div);
                foreach (var t in s.Things) Row(ref h, t, n % 5);
                h.Close(Tag.Section);
                n++;
            }
        }

        private static void Row(ref Html h, ThingRow t, int tint)
        {
            h.Open(Tag.A); h.Class("thing"u8); h.SetUrl(Attr.Href, "/things/", t.Id);
            h.Open(Tag.Span); h.Class("tile"u8); h.Class("t" + tint); Icon.Write(ref h, Ic.Bookmark); h.Close(Tag.Span);
            h.Open(Tag.Span); h.Class("thing-body"u8);
            h.Open(Tag.Span); h.Class("thing-title"u8); h.Text(t.Title); if (t.Quantity > 1) { h.Text(" · "); h.T("thing.quantity_short", ("n", t.Quantity)); } h.Close(Tag.Span);
            h.Open(Tag.Span); h.Class("thing-meta"u8); Badge.Write(ref h, ThingViews.StateKey(t.State), ThingViews.StateKind(t.State)); h.Gap(); h.Open(Tag.Span); h.Class("muted"u8); h.T(ThingViews.OffersKey(t.OfferCount), ("n", t.OfferCount)); h.Close(Tag.Span); h.Close(Tag.Span);
            h.Close(Tag.Span);
            h.Open(Tag.Span); h.Class("thing-side"u8);
            h.Open(Tag.Span); h.Class("thing-price"u8);
            if (t.Price is { } p) ThingViews.Money(ref h, p.Cents, p.Approx && t.State != ThingState.Bought); else h.T("money.none");
            h.Close(Tag.Span);
            ThingViews.Dots(ref h, t.Importance);
            h.Close(Tag.Span);
            h.Close(Tag.A);
        }
    }

    private string Address(string show) => show == "open" ? "/" : "/?show=" + show;

    public override void Define(PageBody page)
    {
        page.Title("overview.title");
        var counts = _view.Counts;
        if (counts.All == 0)
        {
            page.Add(new EmptyState(Ic.Bookmark, "overview.empty", _canWrite ? "overview.empty_text" : "overview.empty_read", _canWrite ? "/things/new" : null, "thing.new") { Dialog = true });
            return;
        }
        page.Add(new MoneyCard(_view.Total));
        page.Add(new Chips("overview.filter",
            new Chip(Address("open"), "overview.filter.open", On: _filter == "open", Count: counts.Open),
            new Chip(Address("bought"), "overview.filter.bought", On: _filter == "bought", Count: counts.Bought),
            new Chip(Address("all"), "overview.filter.all", On: _filter == "all", Count: counts.All)));
        if (_view.Sections.Count == 0) page.Add(new EmptyState(Ic.Search, "overview.none", "overview.none_text"));
        else page.Add(new RoomGroups(_view.Sections));
        if (_canWrite) page.Add(new ActionBar(null, null, new LinkButton("/things/new", "thing.new", ButtonKind.Primary) { IconName = Ic.Plus, Dialog = true }) { Pill = true, InHeadWide = true });
    }
}
