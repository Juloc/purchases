using Base.Ui;
using Purchases.Rooms;

namespace Purchases.Things;

/// <summary>"Edit thing" as a dialog page. The thing is read for the person only: another person's thing (or one that does not exist) is 404 for the page and for the post.</summary>
[Page("/things/{id:guid}/edit", "items.write")]
public sealed class ThingEditPage(ReadThing read, UpdateThing update, ListRooms rooms) : Page
{
    private ThingDetail _thing = new(Guid.Empty, null, "", "", "", 2, 1, "idea", null, null, null, []);
    private IReadOnlyList<RoomRow> _rooms = [];

    public override async ValueTask Load(PageContext c)
    {
        var result = await c.Run(read, c.RouteGuid("id") ?? Guid.Empty);
        if (!result.Ok) { c.Fail(result.Error!); return; }
        _thing = result.Value;
        var list = await c.Run(rooms, default);
        if (!list.Ok) { c.Fail(list.Error!); return; }
        _rooms = list.Value;
    }

    public override async ValueTask<PageResult> Post(PageContext c, FormData form)
    {
        var id = c.RouteGuid("id") ?? Guid.Empty;
        var result = await c.Run(update, new ThingChange(id, form.Get("title"), ThingViews.RoomOf(form.Get("room")), form.Get("note"), ThingViews.ImportanceOf(form.Get("importance")), ThingViews.QuantityOf(form.Get("quantity"))));
        return result.Ok ? PageResult.Redirect("/things/" + id, "hint.thing_changed") : PageResult.From(result.Error!);
    }

    public override void Define(PageBody page)
    {
        var t = _thing;
        page.Title("thing.edit").AddDialog(ThingForm.Dialog("thing.edit", $"/things/{t.Id}/edit", $"/things/{t.Id}", Form, "common.save", _rooms, t.Title, t.RoomId?.ToString("D") ?? "", t.Note, t.Importance.ToString(), t.Quantity.ToString()));
    }
}
