using Base.Ui;
using Purchases.Logic;

namespace Purchases.Things;

/// <summary>
/// One thing (mockup 2): title, state, room, importance and note, its offers as cards (the picked one marked, "Aussuchen" on the others), and the actions: add an offer, mark bought, edit, drop, delete.
/// A thing of another person is 404. One service call (<see cref="ReadThing"/>).
/// </summary>
[Page("/things/{id:guid}", "items.read")]
public sealed class ThingPage(ReadThing read) : Page
{
    private ThingDetail _t = new(Guid.Empty, null, "", "", "", 2, 1, "idea", null, null, null, []);
    private bool _canWrite;

    public override async ValueTask Load(PageContext c)
    {
        _canWrite = c.Allows("items.write");
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _t = result.Value;
    }

    private sealed class Facts(ThingDetail t) : IComponent
    {
        public void Write(ref Html h)
        {
            h.Open(Tag.Div); h.Class("cluster"u8);
            Badge.Write(ref h, ThingViews.StateKey(t.State), ThingViews.StateKind(t.State));
            h.Gap(); h.Open(Tag.Span); h.Class("badge"u8); if (t.RoomId is null) h.T("room.none"); else h.Text(t.RoomName); h.Close(Tag.Span);
            h.Gap(); ThingViews.Dots(ref h, t.Importance);
            if (t.Quantity > 1) { h.Gap(); h.Open(Tag.Span); h.Class("muted"u8); h.T("thing.quantity_short", ("n", t.Quantity)); h.Close(Tag.Span); }
            h.Close(Tag.Div);
            if (t.Note.Length > 0) { h.Open(Tag.P); h.Class("pre"u8); h.Text(t.Note); h.Close(Tag.P); }
            if (t.State == ThingState.Bought && t.PaidCents is { } paid)
            {
                h.Open(Tag.P); h.T("thing.paid"); h.Gap(); h.Open(Tag.B); ThingViews.Money(ref h, paid); h.Close(Tag.B);
                if (t.Quantity > 1) { h.Text(" × " + t.Quantity); }
                if (t.BoughtOn is { } d) { h.Text(" · "); h.ShortDate(d); }
                h.Close(Tag.P);
            }
        }
    }

    private sealed class Offers(ThingDetail t, bool canWrite) : IComponent
    {
        public void Write(ref Html h)
        {
            foreach (var o in t.Offers)
            {
                var picked = o.Id == t.ChosenOfferId;
                h.Open(Tag.Div); h.Class("offer"u8); if (picked) h.Class("picked"u8);
                h.Open(Tag.Div); h.Class("offer-body"u8);
                h.Open(Tag.P); h.Class("offer-title"u8); h.Text(o.Title); h.Close(Tag.P);
                h.Open(Tag.P); h.Class("muted"u8);
                if (Host(o.Url) is { } host) { h.Open(Tag.A); h.Set(Attr.Href, o.Url); h.Set(Attr.Rel, "noopener noreferrer"); h.Set(Attr.Target, "_blank"); Icon.Write(ref h, Ic.External); h.Text(" " + host); h.Close(Tag.A); }
                else h.T("offer.no_link");
                h.Close(Tag.P);
                h.Open(Tag.P); h.Class("offer-price"u8); if (o.PriceCents is { } c) ThingViews.Money(ref h, c); else h.T("money.none"); h.Close(Tag.P);
                if (o.Note.Length > 0) { h.Open(Tag.P); h.Class("pre"u8); h.Text(o.Note); h.Close(Tag.P); }
                h.Close(Tag.Div);
                h.Open(Tag.Div); h.Class("cluster"u8); h.Class("offer-actions"u8);
                if (picked) Badge.Write(ref h, "offer.picked", "accent", Ic.Check);
                if (canWrite)
                {
                    if (!picked) PostButton.Write(ref h, $"/offers/{o.Id}/pick", "offer.pick", ButtonKind.Tonal, Ic.Check);
                    new LinkButton($"/offers/{o.Id}/edit", "common.edit", ButtonKind.Quiet) { IconName = Ic.Edit, Dialog = true }.Write(ref h);
                    new LinkButton($"/offers/{o.Id}/delete", "common.delete", ButtonKind.QuietDanger) { IconName = Ic.Trash, Dialog = true }.Write(ref h);
                }
                h.Close(Tag.Div);
                h.Close(Tag.Div);
            }
        }

        /// <summary>The host of a web address, for the link's text; none for anything that is not http or https.</summary>
        private static string? Host(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.Host : null;
    }

    public override void Define(PageBody page)
    {
        var t = _t;
        page.TitleOf(t.Title).Back("/").KeepTitle().Layout("narrow stack");
        page.Add(new Card(null, new Facts(t)));
        page.Add(new Card("offers.title", t.Offers.Count == 0 ? new El(Tag.P, new T("offers.empty")).Class("muted") : new Offers(t, _canWrite)));
        if (!_canWrite) return;
        var actions = new List<IComponent> { new LinkButton($"/things/{t.Id}/offers/new", "offer.add", ButtonKind.Outline) { IconName = Ic.Plus, Dialog = true } };
        if (t.State == ThingState.Bought) actions.Add(new PostButton($"/things/{t.Id}/unbuy", "thing.undo_bought") { Kind = ButtonKind.Outline, Mini = false, IconName = Ic.Refresh });
        else
        {
            actions.Add(new LinkButton($"/things/{t.Id}/bought", "thing.mark_bought", ButtonKind.Primary) { IconName = Ic.Check, Dialog = true });
            actions.Add(new PostButton($"/things/{t.Id}/state", t.State == ThingState.Dropped ? "thing.take_back" : "thing.drop") { Kind = ButtonKind.Outline, Mini = false, IconName = t.State == ThingState.Dropped ? Ic.Refresh : Ic.Pause, Fields = [("state", t.State == ThingState.Dropped ? "idea" : "dropped")] });
        }
        actions.Add(new LinkButton($"/things/{t.Id}/edit", "common.edit", ButtonKind.Outline) { IconName = Ic.Edit, Dialog = true });
        actions.Add(new LinkButton($"/things/{t.Id}/delete", "common.delete", ButtonKind.QuietDanger) { IconName = Ic.Trash, Dialog = true });
        page.Add(new El(Tag.Div, [.. actions]).Class("cluster").Class("actions-row"));
    }
}
