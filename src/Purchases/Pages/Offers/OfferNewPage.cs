using Base.Ui;

namespace Purchases.Offers;

/// <summary>"New offer" for a thing, as a dialog page: title (the shop or firm), link, price and note. The price is typed as people write it ("1.290,50"). The thing must be the person's own: a foreign thing is 404 for the page and for the post.</summary>
[Page("/things/{id:guid}/offers/new", "items.write")]
public sealed class OfferNewPage(Things.ReadThing read, CreateOffer create) : Page
{
    private Guid _thing;

    public override async ValueTask Load(PageContext c)
    {
        _thing = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(read, _thing);
        if (!result.Ok) c.Fail(result.Error!);
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(create, new NewOffer(id, form.Get("title"), form.Get("url"), form.Get("price"), form.Get("note")));
        return result.Ok ? PageResult.Redirect("/things/" + id, "hint.offer_saved") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page) => page.Title("offer.add").AddDialog(OfferForm.Dialog("offer.add", $"/things/{_thing}/offers/new", $"/things/{_thing}", Form, "thing.add", "", "", "", ""));
}

/// <summary>The form of an offer, shared by the page of a new one and the page of an existing one.</summary>
internal static class OfferForm
{
    public static DialogCard Dialog(string titleKey, string action, string closeHref, FormState state, string saveKey, string title, string url, string price, string note)
    {
        const string id = "dialog-form";
        return new DialogCard(titleKey, closeHref,
            [new Form(action,
                new FormControl("title", "offer.col.title", state, maxLength: 200, start: title).Required().Hints("off"),
                new FormControl("url", "offer.col.url", state, maxLength: 1000, start: url).Hint("offer.url_hint").Hints("off"),
                new FormControl("price", "offer.col.price", state, start: price).Hint("offer.price_hint").Hints("off"),
                new FormControl("note", "offer.col.note", state, ControlKind.Multiline, maxLength: 2000, start: note)) { Id = id }],
            [],
            [new LinkButton(closeHref, "common.cancel", ButtonKind.Quiet) { IconName = Ic.X }, new Button(saveKey, ButtonKind.Primary) { FormId = id, IconName = Ic.Check }]);
    }
}
