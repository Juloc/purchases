using Base.Ui;
using Purchases.Things;

namespace Purchases.Offers;

/// <summary>What the "Aussuchen" button posts: the offer becomes the picked one of its thing. No page of its own (a get answers 405); another person's offer is 404.</summary>
[Page("/offers/{id:guid}/pick", "items.write", PostOnly = true, MaxBody = 4096)]
public sealed class OfferPickPage(PickOffer pick) : Page
{
    public override ValueTask Load(PageContext c) => ValueTask.CompletedTask;
    public override void Define(PageBody page) { }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var result = await c.Run(pick, c.RouteGuid("id") ?? Guid.Empty);
        return result.Ok ? PageResult.Redirect("/things/" + result.Value, "hint.offer_picked") : PageResult.From(result.Error!);
    }
}

/// <summary>The question before an offer is deleted, and the delete itself (it cannot be undone, so it asks first, decision 485).</summary>
[Page("/offers/{id:guid}/delete", "items.write", MaxBody = 4096)]
public sealed class OfferDeletePage(ReadOffer read, DeleteOffer delete) : Page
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
        var result = await c.Run(delete, c.RouteGuid("id") ?? Guid.Empty);
        return result.Ok ? PageResult.Redirect("/things/" + result.Value, "hint.offer_deleted") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page) =>
        page.Title("offer.delete_title").AddDialog(new Confirm("offer.delete_title", "offer.delete_text", "title", _o.Title, "common.delete", $"/offers/{_o.Id}/delete", $"/things/{_o.ThingId}") { IconName = Ic.Trash });
}
