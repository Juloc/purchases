using Base.Ui;
using Purchases.Logic;
using Purchases.Things;

namespace Purchases.Offers;

/// <summary>"Edit offer" as a dialog page. Another person's offer (or one that does not exist) is 404 for the page and for the post.</summary>
[Page("/offers/{id:guid}/edit", "items.write")]
public sealed class OfferEditPage(ReadOffer read, UpdateOffer update) : Page
{
    private OfferRow _o = new(Guid.Empty, Guid.Empty, "", "", null, "");

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _o = result.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(update, new OfferChange(id, form.Get("title"), form.Get("url"), form.Get("price"), form.Get("note")));
        if (!result.Ok) return PageResult.From(result.Error!);
        var back = await c.Run(read, id);
        return PageResult.Redirect(back.Ok ? "/things/" + back.Value.ThingId : "/", "hint.offer_changed");
    }

    public override void Define(PageBody page)
    {
        var o = _o;
        page.Title("offer.edit").AddDialog(OfferForm.Dialog("offer.edit", $"/offers/{o.Id}/edit", $"/things/{o.ThingId}", Form, "common.save", o.Title, o.Url, o.PriceCents is { } c ? Money.ForField(c) : "", o.Note));
    }
}
