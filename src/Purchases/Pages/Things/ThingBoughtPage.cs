using Base.Ui;
using Purchases.Logic;

namespace Purchases.Things;

/// <summary>
/// "Bought" as a dialog page: the price paid for one piece and the day. The field starts with the picked offer's price, else the lowest offer's, so most of the time the person only confirms.
/// </summary>
[Page("/things/{id:guid}/bought", "items.write")]
public sealed class ThingBoughtPage(ReadThing read, MarkBought mark) : Page
{
    private ThingDetail _thing = new(Guid.Empty, null, "", "", "", 2, 1, "idea", null, null, null, []);

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _thing = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(mark, new Purchase(id, form.Get("paid"), form.Get("day")));
        return result.Ok ? PageResult.Redirect("/things/" + id, "hint.thing_bought") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page)
    {
        var t = _thing;
        var offer = t.Offers.FirstOrDefault(o => o.Id == t.ChosenOfferId)?.PriceCents ?? t.Offers.Where(o => o.PriceCents is not null).Select(o => o.PriceCents).Min();
        const string id = "dialog-form";
        var today = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        page.Title("thing.bought").AddDialog(new DialogCard("thing.bought", $"/things/{t.Id}",
            [new Form($"/things/{t.Id}/bought",
                new FormControl("paid", "bought.paid", Form, start: (t.PaidCents ?? offer) is { } v ? Money.ForField(v) : "").Required().Hint("bought.paid_hint").Hints("off"),
                new FormControl("day", "bought.day", Form, ControlKind.Date, start: today).Required()) { Id = id }],
            [],
            [new LinkButton($"/things/{t.Id}", "common.cancel", ButtonKind.Quiet) { IconName = Ic.X }, new Button("thing.mark_bought", ButtonKind.Primary) { FormId = id, IconName = Ic.Check }]));
    }
}
